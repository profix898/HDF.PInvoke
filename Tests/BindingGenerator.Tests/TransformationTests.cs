using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Checks representative syntax, ABI, and ownership transformations without loading HDF5.
/// </summary>
[TestClass]
public sealed class TransformationTests
{
    /// <summary>Disambiguates private caches in partial declarations without depending on checkout paths.</summary>
    [TestMethod]
    public void PartialClassCachesHaveStableDistinctNames()
    {
        var first = "partial class H5 { [LibraryImport(Constants.DLLFileName, EntryPoint = \"first\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial int First(string text); }".Replace("EntryPoint = \"first\"", "EntryPoint = \"first\", StringMarshalling = StringMarshalling.Utf8");
        var second = first.Replace("first", "second").Replace("First", "Second");
        var a = BindingSource.Generate(first, out _, relativePath: "First.cs", path: "/one/First.cs");
        var b = BindingSource.Generate(second, out _, relativePath: "Second.cs", path: "/two/Second.cs");
        var namesA = CSharpSyntaxTree.ParseText(a).GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>().Select(n => n.Identifier.ValueText).Where(n => n.StartsWith("__Legacy")).ToArray();
        var namesB = CSharpSyntaxTree.ParseText(b).GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>().Select(n => n.Identifier.ValueText).Where(n => n.StartsWith("__Legacy")).ToArray();

        Assert.AreEqual(1, namesA.Length);
        Assert.AreEqual(1, namesB.Length);
        Assert.AreNotEqual(namesA[0], namesB[0]);
        Assert.AreEqual(a, BindingSource.Generate(first, out _, relativePath: "First.cs", path: "/different/First.cs"));
    }

    /// <summary>
    /// Preserves the established signature, ownership, metadata, and ABI conversion contracts.
    /// </summary>
    [TestMethod]
    public void PreservesSharedBindingContracts()
    {
        var declaration = "[LibraryImport(Constants.DLLFileName, EntryPoint = \"example\", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial int Call(string text, ref int value);";
        var output = BindingSource.Generate("partial class H5 { " + declaration + " }", out var count);
        Require(count == 1 && !output.Contains("LibraryImport(") && !output.Contains("UnmanagedCallConv("), "Replace LibraryImport and UnmanagedCallConv attributes cleanly");
        Require(output.Contains("CacheValue") && output.Contains("ref value") && !output.Contains("partial int Call"), "Preserve lazy initialization and strip partial modifier");
        Require(output.Contains("typeof(UTF8Marshaler)") && !output.Contains("MarshalCookie"), "Own forward-call string allocations");

        Require(output.Contains("LazyInitializer.EnsureInitialized"), "Keep failed lookups retryable");

        BindingSource.Generate("partial class H5 {\n#if CUSTOM\n" + declaration + "\n#endif\n}", out var conditionalCount, new[] { "CUSTOM" });
        Require(conditionalCount == 1, "Honor the compilation's preprocessor symbols");

        var documented = BindingSource.Generate("partial class H5 {\n/// <summary>Example</summary>\n" + declaration + "\n}", out _);
        var documentedMethod = CSharpSyntaxTree.ParseText(documented).GetRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == "Call");
        Require(documentedMethod.GetLeadingTrivia().ToFullString().Contains("Example"), "Preserve import XML documentation");

        var managedCallback = "class H5 { public delegate int Callback(string text); }";
        Require(BindingSource.Generate(managedCallback, out _).Contains("string text"), "Allow bridged managed callback delegates");

        var literal = "class H5 { public const string Text = \"UnmanagedType.LPUTF8Str\"; }";
        Require(BindingSource.Generate(literal, out _).Contains("\"UnmanagedType.LPUTF8Str\""), "Preserve string literals");

        ExpectFailure("partial class H5 { " + declaration.Replace("Constants.DLLFileName", "\"other\"") + " }", "Reject unknown libraries");
        ExpectFailure("partial class H5 { " + declaration.Replace("StringMarshalling = StringMarshalling.Utf8", "StringMarshalling = StringMarshalling.Utf16") + " }", "Reject non-UTF8 StringMarshalling");
        ExpectFailure("partial class H5 { [LibraryImport(Constants.DLLFileName, EntryPoint = \"example\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial int Call(string text); }", "Require StringMarshalling.Utf8 for string parameters");
        ExpectFailure("partial class H5 { [LibraryImport(Constants.DLLFileName, EntryPoint = \"example\")] public static partial int Call(); }", "Require UnmanagedCallConv Cdecl");
        ExpectFailure("class H5 { [DllImport(Constants.DLLFileName, EntryPoint = \"example\", CallingConvention = CallingConvention.Cdecl)] public static extern int Call(); }", "Reject legacy DllImport in shared declarations");
        ExpectFailure("class H5 { struct Unknown { [MarshalAs(UnmanagedType.LPUTF8Str)] public string value; } }", "Reject unbridged UTF-8 fields");
        ExpectFailure("class H5 { [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int Callback(string text); }", "Reject string parameters on UnmanagedFunctionPointer delegates");
        ExpectFailure("class H5 { public delegate int Callback([MarshalAs(UnmanagedType.LPUTF8Str)] string text); }", "Reject LPUTF8Str on shared delegates");

        ExpectFailure("class H5 { public delegate string Callback(); }", "Reject unbridged string results");
        ExpectFailure("class H5 { public delegate int Callback(ref string text); }", "Reject unbridged string outputs");

        var getter = "partial class H5F { [LibraryImport(Constants.DLLFileName, EntryPoint = \"H5Fget_mdc_config\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial int Get(int file, ref H5AC.cache_config_t config); }";
        output = BindingSource.Generate(getter, out _);
        Require(!output.Contains("FromManaged(config)") && output.Contains("version = config.version") && output.Contains("if (result >= 0)"), "Preserve getter input and failure semantics");

        var faplGetter = "partial class H5P { [LibraryImport(Constants.DLLFileName, EntryPoint = \"H5Pget_mdc_config\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial int Get(long plist, ref H5AC.cache_config_t config); }";
        output = BindingSource.Generate(faplGetter, out _);
        Require(!output.Contains("FromManaged(config)") && output.Contains("version = config.version") && output.Contains("if (result >= 0)"), "Preserve FAPL getter input and failure semantics");

        // Read the generated declaration to check parameter attributes and private XML suppression.
        var method = CSharpSyntaxTree.ParseText(BindingSource.Generate("partial class H5 { " + declaration + " }", out _)).GetRoot()
            .DescendantNodes().OfType<DelegateDeclarationSyntax>().Single();
        Require(method.ParameterList.Parameters[1].Modifiers.ToString() == "ref", "Preserve delegate parameter modifiers");
        Require(!method.GetLeadingTrivia().ToFullString().Contains("<summary>"), "Omit XML documentation bloat on private generated delegates");

        var layout = "class H5AC { public struct cache_config_t {\n/// <summary>A CLong value.</summary>\npublic CLong epoch_length; } }";
        var generatedLayout = CSharpSyntaxTree.ParseText(BindingSource.Generate(layout, out _)).GetRoot()
            .DescendantNodes().OfType<StructDeclarationSyntax>().Single(s => s.Identifier.ValueText == "WindowsCacheConfig");
        var field = generatedLayout.Members.OfType<FieldDeclarationSyntax>().Single();
        Require(field.Declaration.Type.ToString() == "int" && field.GetLeadingTrivia().ToFullString().Contains("A CLong value."),
            "Change Windows field storage without rewriting documentation");
        Require(generatedLayout.GetLeadingTrivia().ToFullString().Contains("<summary>") &&
            generatedLayout.Members.OfType<MethodDeclarationSyntax>().All(m => m.GetLeadingTrivia().ToFullString().Contains("<summary>")),
            "Document generated Windows layout conversions");
        var direct = BindingSource.Generate("using hid_t = System.Int64; partial class H5 { [LibraryImport(Constants.DLLFileName, EntryPoint = \"direct\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial int Call(hid_t id, ref uint value, out IntPtr size, byte* buffer = null); }", out _);
        Require(direct.Contains("delegate* unmanaged[Cdecl]<hid_t, uint*, IntPtr*, byte*, int>") && !direct.Contains("UnmanagedFunctionPointer"), "Call blittable imports through a function pointer");
        Require(direct.Contains("size = default;") && direct.Contains("fixed (uint* __p1 = &value)") && direct.Contains("fixed (IntPtr* __p2 = &size)"), "Pin by-reference arguments of direct calls");
        Require(direct.Contains("NativeDependencies.GetExport(Constants.DLLFileName, \"direct\")") && direct.Contains("LegacyImport(Constants.DLLFileName, \"direct\")") && direct.Contains("byte* buffer = null"), "Keep lazy lookup, export metadata and defaults on direct calls");
        var enumImport = BindingSource.Generate("partial class H5 { [LibraryImport(Constants.DLLFileName, EntryPoint = \"byEnum\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial void Call(type_t type); }", out _);
        var localEnum = BindingSource.Generate("partial class H5 { enum type_t : byte { Normal } [LibraryImport(Constants.DLLFileName, EntryPoint = \"byEnum\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial void Call(type_t type); }", out _);
        Require(localEnum.Contains("delegate* unmanaged"), "Use a direct call for a locally declared enum");
        Require(enumImport.Contains("UnmanagedFunctionPointer") && !enumImport.Contains("delegate* unmanaged"), "Keep delegate marshalling for types defined elsewhere");
        var voidImport = BindingSource.Generate("partial class H5 { [LibraryImport(Constants.DLLFileName, EntryPoint = \"none\"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])] public static partial void Call(); }", out _);
        Require(voidImport.Contains("delegate* unmanaged[Cdecl]<void>") && !voidImport.Contains("return (("), "Call void imports without a return value");
    }

    /// <summary>
    /// Requires unsupported source declarations to fail generation with an explicit diagnostic.
    /// </summary>
    private static void ExpectFailure(string source, string description)
    {
        try
        {
            BindingSource.Generate(source, out _);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException(description);
    }

    /// <summary>
    /// Stops the regression check when a required generated-code invariant is not satisfied.
    /// </summary>
    private static void Require(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException(description);
        }
    }
}
