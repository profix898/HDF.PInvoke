using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Replaces source-generated LibraryImport declarations with function-pointer calls or typed delegates, lazy export caches, and targeted ABI bridges for .NET Standard 2.0.
/// </summary>
sealed class LegacyBindings : CSharpSyntaxRewriter
{
    /// <summary>Propagates compiler cancellation through declaration traversal.</summary>
    private readonly CancellationToken cancellationToken;

    /// <summary>Disambiguates generated members in partial classes spread across input files.</summary>
    private readonly string sourceIdentity;

    /// <summary>Creates a binding rewriter for the current compiler operation.</summary>
    internal LegacyBindings(CancellationToken cancellationToken = default, string sourceIdentity = "")
    {
        this.cancellationToken = cancellationToken;
        this.sourceIdentity = sourceIdentity;
    }

    /// <summary>Maps file-level using aliases such as <c>hid_t</c> to their target type names.</summary>
    private readonly Dictionary<string, string> aliases = new();

    /// <summary>C# keywords for types whose managed and native representations are identical.</summary>
    private static readonly HashSet<SyntaxKind> BlittableKeywords = new()
    {
        SyntaxKind.SByteKeyword, SyntaxKind.ByteKeyword, SyntaxKind.ShortKeyword, SyntaxKind.UShortKeyword, SyntaxKind.IntKeyword,
        SyntaxKind.UIntKeyword, SyntaxKind.LongKeyword, SyntaxKind.ULongKeyword, SyntaxKind.FloatKeyword, SyntaxKind.DoubleKeyword
    };

    /// <summary>Framework names for types whose managed and native representations are identical.</summary>
    private static readonly HashSet<string> BlittableNames = new(StringComparer.Ordinal)
    {
        "SByte", "Byte", "Int16", "UInt16", "Int32", "UInt32", "Int64", "UInt64", "Single", "Double", "IntPtr", "UIntPtr", "nint", "nuint"
    };

    /// <summary>Records using aliases before the declarations that rely on them are rewritten.</summary>
    public override SyntaxNode? VisitCompilationUnit(CompilationUnitSyntax node)
    {
        foreach (var directive in node.Usings.Where(u => u.Alias != null && u.Name != null))
        {
            aliases[directive.Alias!.Name.Identifier.ValueText] = directive.Name!.ToString();
        }

        return base.VisitCompilationUnit(node);
    }

    /// <summary>
    /// Recognizes integer, floating-point and pointer types that need no marshalling.
    /// External enum and structure definitions require the marshalling fallback.
    /// </summary>
    private bool IsBlittable(TypeSyntax? type, bool allowVoid = false)
    {
        switch (type)
        {
            case PointerTypeSyntax pointer:
                return IsBlittable(pointer.ElementType, true);
            case PredefinedTypeSyntax predefined:
                return BlittableKeywords.Contains(predefined.Keyword.Kind()) || (allowVoid && predefined.Keyword.IsKind(SyntaxKind.VoidKeyword));
            case null:
                return false;
        }

        var name = type.ToString();

        if (aliases.TryGetValue(name, out var target))
        {
            name = target;
        }

        if (name.StartsWith("System.", StringComparison.Ordinal))
        {
            name = name.Substring("System.".Length);
        }

        // Only classify enums whose declaration is visible in the same class and input file.
        if (type is IdentifierNameSyntax && type.Ancestors().OfType<ClassDeclarationSyntax>().FirstOrDefault() is { } owner &&
            owner.Members.OfType<EnumDeclarationSyntax>().Any(e => e.Identifier.ValueText == name)) return true;

        return BlittableNames.Contains(name);
    }

    /// <summary>
    /// Selects imports that can be called through a function pointer: blittable values, and blittable
    /// <c>ref</c>/<c>out</c> arguments that only need pinning.
    /// </summary>
    private bool IsDirectCall(MethodDeclarationSyntax method) =>
        IsBlittable(method.ReturnType, true) &&
        method.AttributeLists.All(a => a.Target == null) &&
        method.ParameterList.Parameters.All(p => p.AttributeLists.Count == 0 && IsBlittable(p.Type) &&
            (p.Modifiers.Count == 0 || (p.Modifiers.Count == 1 && p.Type is not PointerTypeSyntax &&
                (p.Modifiers[0].IsKind(SyntaxKind.RefKeyword) || p.Modifiers[0].IsKind(SyntaxKind.OutKeyword)))));

    /// <summary>
    /// Builds a forwarder that calls the lazily resolved export directly, without a delegate or marshalling stub.
    /// </summary>
    private static BlockSyntax CreateDirectCall(MethodDeclarationSyntax method, string field, string library, string entryPoint)
    {
        var parameters = method.ParameterList.Parameters;
        var signature = string.Join(", ", parameters.Select(p => p.Type + (p.Modifiers.Count == 0 ? "" : "*")).Append(method.ReturnType.ToString()));
        var arguments = string.Join(", ", parameters.Select((p, i) => p.Modifiers.Count == 0 ? p.Identifier.Text : "__p" + i));
        var initialize = string.Join(" ", parameters.Where(p => p.Modifiers.Any(SyntaxKind.OutKeyword)).Select(p => $"{p.Identifier.Text} = default;"));
        var pins = string.Join(" ", parameters.Select((p, i) => p.Modifiers.Count == 0 ? "" : $"fixed ({p.Type}* __p{i} = &{p.Identifier.Text})"));
        var result = method.ReturnType is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.VoidKeyword } ? "" : "return ";

        // A failed lookup leaves the field empty so corrected configuration can be retried.
        return (BlockSyntax)SyntaxFactory.ParseStatement($$"""
            {
                var __function = {{field}};
                if (__function == System.IntPtr.Zero) { {{field}} = __function = NativeDependencies.GetExport({{library}}, {{entryPoint}}); }
                {{initialize}}
                {{pins}} { {{result}}((delegate* unmanaged[Cdecl]<{{signature}}>)__function)({{arguments}}); }
            }
            """);
    }

    /// <summary>Checks cancellation before traversing each declaration node.</summary>
    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return base.Visit(node);
    }

    /// <summary>
    /// Gets the number of imports rewritten in the current source file.
    /// </summary>
    public int Count
    {
        get;
        private set;
    }

    /// <summary>
    /// Builds a deferred delegate cache whose failed symbol lookup can be retried.
    /// </summary>
    private static IEnumerable<MemberDeclarationSyntax> CreateCache(string name, string delegateType, string library, string entryPoint)
    {
        // The .NET Standard reference assembly lacks the non-null return annotation on EnsureInitialized.
        yield return SyntaxFactory.ParseMemberDeclaration($"private static {delegateType}? {name}Value;")!;
        yield return SyntaxFactory.ParseMemberDeclaration($"private static {delegateType} {name} => System.Threading.LazyInitializer.EnsureInitialized(ref {name}Value, () => NativeDependencies.GetFunction<{delegateType}>({library}, {entryPoint}))!;")!;
    }

    /// <summary>
    /// Preserves field metadata while replacing the Windows C long storage type with a 32-bit integer.
    /// </summary>
    private static string WindowsField(FieldDeclarationSyntax field)
    {
        var type = field.Declaration.Type;

        if (type.ToString() is "CLong" or "System.Runtime.InteropServices.CLong")
        {
            type = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.IntKeyword)).WithTriviaFrom(type);
        }

        return field.WithDeclaration(field.Declaration.WithType(type)).ToFullString();
    }

    /// <summary>Matches an attribute by short or qualified name, with an optional Attribute suffix.</summary>
    private static bool IsAttributeNamed(AttributeSyntax attribute, string shortName)
    {
        var name = attribute.Name.ToString();

        return name == shortName || name == shortName + "Attribute" ||
               name.EndsWith("." + shortName, StringComparison.Ordinal) ||
               name.EndsWith("." + shortName + "Attribute", StringComparison.Ordinal);
    }

    private static bool IsStringType(TypeSyntax? type) => (type is NullableTypeSyntax nullable ? nullable.ElementType : type)?.ToString() is "string" or "String" or "System.String";

    private static bool SpecifiesCdecl(AttributeSyntax callConv)
    {
        if (callConv.ArgumentList == null || callConv.ArgumentList.Arguments.Count != 1)
        {
            return false;
        }

        var arg = callConv.ArgumentList.Arguments[0];

        if (arg.NameEquals?.Name.Identifier.ValueText != "CallConvs")
        {
            return false;
        }

        var types = arg.Expression.DescendantNodesAndSelf().OfType<TypeOfExpressionSyntax>().Select(t => t.Type.ToString()).ToArray();

        return types.Length == 1 && (types[0] == "CallConvCdecl" || types[0] == "System.Runtime.CompilerServices.CallConvCdecl");
    }

    /// <summary>
    /// Rewrites imports within a class while preserving shared API signatures, documentation, and conditional directives.
    /// </summary>
    public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        var members = new List<MemberDeclarationSyntax>();

        foreach (var member in node.Members)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (member is not MethodDeclarationSyntax method)
            {
                members.Add((MemberDeclarationSyntax)Visit(member)!);

                if (member is StructDeclarationSyntax structure && structure.Identifier.ValueText == "cache_config_t")
                {
                    var fields = structure.Members.OfType<FieldDeclarationSyntax>().ToArray();

                    // Copy field documentation while substituting only the platform-dependent C long type.
                    var nativeFields = string.Join("\n", fields.Select(WindowsField));

                    // Fixed buffers require an element copy; scalar fields can use an object initializer.
                    var plainFields = fields.Where(f => !f.Modifiers.Any(SyntaxKind.FixedKeyword));
                    var toNative = string.Join(",", plainFields.SelectMany(f => f.Declaration.Variables).Select(v => v.Identifier.ValueText)
                        .Select(n => $"{n} = " + (n == "epoch_length" ? "checked((int)value.epoch_length.Value.ToInt64())" : $"value.{n}")));
                    var toManaged = string.Join(",", plainFields.SelectMany(f => f.Declaration.Variables).Select(v => v.Identifier.ValueText)
                        .Select(n => $"{n} = " + (n == "epoch_length" ? "new CLong(value.epoch_length)" : "value." + n)));

                    // Include the terminator slot declared by the native fixed-size filename buffer.
                    var copyBuffer = "for (int i = 0; i <= MAX_TRACE_FILE_NAME_LEN; i++) result.trace_file_name[i] = value.trace_file_name[i]; return result;";

                    // Windows C long is 32-bit even in a 64-bit process.
                    members.Add(SyntaxFactory.ParseMemberDeclaration($$"""
                        /// <summary>Matches the Windows cache configuration ABI with a 32-bit C long field.</summary>
                        internal struct WindowsCacheConfig
                        {
                            {{nativeFields}}

                            /// <summary>Converts managed configuration to Windows layout with checked narrowing.</summary>
                            internal static WindowsCacheConfig FromManaged(cache_config_t value)
                            {
                                var result = new WindowsCacheConfig { {{toNative}} };
                                {{copyBuffer}}
                            }

                            /// <summary>Copies native output into the shared managed configuration layout.</summary>
                            internal cache_config_t ToManaged()
                            {
                                var value = this;
                                var result = new cache_config_t { {{toManaged}} };
                                {{copyBuffer}}
                            }
                        }
                        """)!);
                }

                continue;
            }

            if (method.AttributeLists.SelectMany(a => a.Attributes).Any(a => IsAttributeNamed(a, "DllImport")))
            {
                throw new BindingGenerationException("Use LibraryImport with UnmanagedCallConv instead of DllImport.", method.GetLocation());
            }

            var imports = method.AttributeLists.SelectMany(a => a.Attributes)
                .Where(a => IsAttributeNamed(a, "LibraryImport")).ToArray();

            if (imports.Length > 1)
            {
                throw new BindingGenerationException("Expected one LibraryImport attribute per declaration.", method.GetLocation());
            }

            var import = imports.SingleOrDefault();

            if (import == null)
            {
                members.Add(method);
                continue;
            }

            // Only static partial declarations without bodies may acquire a generated legacy forwarding body.
            if (!method.Modifiers.Any(SyntaxKind.StaticKeyword) || !method.Modifiers.Any(SyntaxKind.PartialKeyword) ||
                method.Modifiers.Any(SyntaxKind.ExternKeyword) || method.TypeParameterList != null ||
                method.Body != null || method.ExpressionBody != null)
            {
                throw new BindingGenerationException("Expected a static, non-generic partial LibraryImport without a method body.", method.GetLocation());
            }

            var callConvs = method.AttributeLists.SelectMany(a => a.Attributes)
                .Where(a => IsAttributeNamed(a, "UnmanagedCallConv")).ToArray();

            if (callConvs.Length != 1 || !SpecifiesCdecl(callConvs[0]))
            {
                throw new BindingGenerationException("Expected [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] on LibraryImport declaration.", method.GetLocation());
            }

            if (import.ArgumentList == null || import.ArgumentList.Arguments.Count == 0)
            {
                throw new BindingGenerationException("Missing import library.", method.GetLocation());
            }

            var arguments = import.ArgumentList.Arguments;
            var library = arguments[0].Expression.ToString();

            if (library is not ("Constants.DLLFileName" or "Constants.HLDLLFileName"))
            {
                throw new BindingGenerationException($"Unexpected import library: {library}", method.GetLocation());
            }

            var named = new Dictionary<string, string>();

            foreach (var argument in arguments.Skip(1))
            {
                var name = argument.NameEquals?.Name.Identifier.ValueText;

                if (name == null || named.ContainsKey(name))
                {
                    throw new BindingGenerationException("Expected unique named LibraryImport options after the library argument.", argument.GetLocation());
                }

                named.Add(name, argument.Expression.ToString());
            }

            if (!named.TryGetValue("EntryPoint", out var entryPoint))
            {
                throw new BindingGenerationException("Missing explicit entry point.", method.GetLocation());
            }

            named.Remove("EntryPoint");

            var hasStringParameter = method.ParameterList.Parameters.Any(p => IsStringType(p.Type));
            var hasUtf8StringMarshalling = false;
            var marshalCookie = "";

            if (named.TryGetValue("StringMarshalling", out var stringMarshalling))
            {
                if (stringMarshalling is not ("StringMarshalling.Utf8" or "System.Runtime.InteropServices.StringMarshalling.Utf8"))
                {
                    throw new BindingGenerationException("Unsupported StringMarshalling mode; use StringMarshalling.Utf8.", method.GetLocation());
                }

                hasUtf8StringMarshalling = true;
                named.Remove("StringMarshalling");
            }

            if (named.TryGetValue("StringMarshallingCustomType", out var customType))
            {
                if (customType != "typeof(StrictUtf8Marshaller)" || hasUtf8StringMarshalling)
                {
                    throw new BindingGenerationException("Unsupported StringMarshallingCustomType; use typeof(StrictUtf8Marshaller) alone.", method.GetLocation());
                }

                hasUtf8StringMarshalling = true;
                marshalCookie = ", MarshalCookie = \"strict\"";
                named.Remove("StringMarshallingCustomType");
            }

            if (hasStringParameter && !hasUtf8StringMarshalling)
            {
                throw new BindingGenerationException("String parameters in LibraryImport require StringMarshallingCustomType = typeof(StrictUtf8Marshaller) or StringMarshalling = StringMarshalling.Utf8.", method.GetLocation());
            }

            // Reject new import options until their delegate-marshalling equivalents are understood.
            var supported = new[] { "SetLastError" };

            if (named.Keys.Any(k => !supported.Contains(k)))
            {
                throw new BindingGenerationException("Unsupported LibraryImport option.", method.GetLocation());
            }

            var pointerOptions = string.Join("", named.Select(p => $", {p.Key} = {p.Value}"));
            var suffix = "__Legacy" + sourceIdentity + Count++;

            if (named.Count == 0 && IsDirectCall(method))
            {
                var field = suffix + "Pointer";
                members.Add(SyntaxFactory.ParseMemberDeclaration($"private static System.IntPtr {field};")!);
                var direct = method.WithAttributeLists(SyntaxFactory.List(method.AttributeLists
                        .Select(list => list.WithAttributes(SyntaxFactory.SeparatedList(list.Attributes.Where(a => a != import && a != callConvs[0]))))
                        .Where(list => list.Attributes.Count != 0)))
                    .WithModifiers(SyntaxFactory.TokenList(method.Modifiers.Where(m => !m.IsKind(SyntaxKind.PartialKeyword) && !m.IsKind(SyntaxKind.UnsafeKeyword))
                        .Append(SyntaxFactory.Token(SyntaxKind.UnsafeKeyword))))
                    .WithSemicolonToken(default)
                    .WithBody(CreateDirectCall(method, field, library, entryPoint))
                    .AddAttributeLists(SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Attribute(SyntaxFactory.ParseName("LegacyImport"), SyntaxFactory.ParseAttributeArgumentList($"({library}, {entryPoint})")))));
                members.Add(direct.WithLeadingTrivia(method.GetLeadingTrivia()));
                continue;
            }

            var returnAttributes = string.Join("\n", method.AttributeLists.Where(a => a.Target?.Identifier.ValueText == "return"));
            var utf8Attribute = SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(
                SyntaxFactory.Attribute(
                    SyntaxFactory.ParseName("MarshalAs"),
                    SyntaxFactory.ParseAttributeArgumentList($"(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(UTF8Marshaler){marshalCookie})"))));

            // Delegate parameter attributes retain marshalling semantics and attach UTF8Marshaler to owned forward-call strings.
            var parameters = method.ParameterList.WithParameters(SyntaxFactory.SeparatedList(
                method.ParameterList.Parameters.Select(p =>
                {
                    var stripped = p.WithDefault(null);

                    return IsStringType(stripped.Type) ? stripped.AddAttributeLists(utf8Attribute) : stripped;
                })));
            var declaration = $"[UnmanagedFunctionPointer(CallingConvention.Cdecl{pointerOptions}), System.Security.SuppressUnmanagedCodeSecurity] {returnAttributes} private delegate {method.ReturnType} {suffix}Delegate{parameters};";
            members.Add(SyntaxFactory.ParseMemberDeclaration(declaration)!);

            // Lazy caches avoid loading HDF5 before Configure or dont_atexit can run.
            members.AddRange(CreateCache(suffix + "Cache", suffix + "Delegate", library, entryPoint));

            // Default values belong on the public API; ref/out/in modifiers must also survive forwarding.
            var actuals = string.Join(", ", method.ParameterList.Parameters.Select(p =>
                string.Join(" ", p.Modifiers.Where(m => m.IsKind(SyntaxKind.RefKeyword) || m.IsKind(SyntaxKind.OutKeyword) || m.IsKind(SyntaxKind.InKeyword)).Select(m => m.Text).Append(p.Identifier.Text))));
            var callConvAttr = callConvs[0];
            var lists = method.AttributeLists.Select(list => list.WithAttributes(SyntaxFactory.SeparatedList(list.Attributes.Where(a => a != import && a != callConvAttr))))
                .Where(list => list.Attributes.Count != 0);
            var body = SyntaxFactory.ArrowExpressionClause(SyntaxFactory.ParseExpression($"{suffix}Cache({actuals})"));
            var implementation = method.WithAttributeLists(SyntaxFactory.List(lists))
                .WithModifiers(SyntaxFactory.TokenList(method.Modifiers.Where(m => !m.IsKind(SyntaxKind.PartialKeyword))))
                .WithExpressionBody(body).WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));

            // Keep export metadata available to validation even though LibraryImport itself is removed.
            implementation = implementation.AddAttributeLists(SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(
                SyntaxFactory.Attribute(SyntaxFactory.ParseName("LegacyImport"), SyntaxFactory.ParseAttributeArgumentList($"({library}, {entryPoint})")))));
            var config = method.ParameterList.Parameters.SingleOrDefault(p => p.Type!.ToString() == "H5AC.cache_config_t");

            if (config != null)
            {
                var windowsDeclaration = declaration.Replace(suffix + "Delegate", suffix + "WindowsDelegate")
                                                                                    .Replace("H5AC.cache_config_t", "H5AC.WindowsCacheConfig");
                members.Add(SyntaxFactory.ParseMemberDeclaration(windowsDeclaration)!);
                members.AddRange(CreateCache(suffix + "WindowsCache", suffix + "WindowsDelegate", library, entryPoint));
                var name = config.Identifier.Text;
                var windowsArgs = actuals.Replace("ref " + name, "ref native");

                // A getter consumes only version and must not overwrite caller state when native code fails.
                var isGetter = entryPoint is "\"H5Fget_mdc_config\"" or "\"H5Pget_mdc_config\"";
                var conversion = isGetter ? $"new H5AC.WindowsCacheConfig {{ version = {name}.version }}" : $"H5AC.WindowsCacheConfig.FromManaged({name})";
                var copyBack = isGetter ? $"if (result >= 0) {name} = native.ToManaged();" : string.Empty;
                var code = $"{{ if (!LegacyNativeLibrary.IsWindows) return {suffix}Cache({actuals}); var native = {conversion}; var result = {suffix}WindowsCache({windowsArgs}); {copyBack} return result; }}";
                implementation = implementation.WithExpressionBody(null).WithSemicolonToken(default)
                    .WithBody((BlockSyntax)SyntaxFactory.ParseStatement(code));
            }

            // Removing an attribute list must not discard the method's XML docs or directives.
            members.Add(implementation.WithLeadingTrivia(method.GetLeadingTrivia()));
        }

        return node.WithMembers(SyntaxFactory.List(members));
    }
}
