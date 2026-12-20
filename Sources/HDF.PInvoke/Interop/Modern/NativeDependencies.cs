using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: DisableRuntimeMarshalling]
[assembly: TypeForwardedTo(typeof(CLong))]
[assembly: TypeForwardedTo(typeof(CULong))]

namespace HDF.PInvoke
{
    // Resolves imports and packaged assets through the .NET runtime.
    public static partial class NativeDependencies
    {
        private static bool IsWindows => OperatingSystem.IsWindows();

        private static bool IsMacOS => OperatingSystem.IsMacOS();

        private static bool IsAbsolutePath(string path) => Path.IsPathFullyQualified(path);

        // Registration must precede any P/Invoke, including types without a static constructor.
        // Do not load HDF5 here: callers can still configure a private native directory.
        /// <summary>
        /// Registers the assembly's native resolver before any managed API can invoke HDF5.
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2255", Justification = "Register the native resolver before any public P/Invoke can execute.")]
        [ModuleInitializer]
        internal static void InitializeResolver() =>
            NativeLibrary.SetDllImportResolver(typeof(NativeDependencies).Assembly, Resolve);

        /// <summary>
        /// Detects musl without relying on the portable runtime identifier, which distribution-built runtimes replace with their own.
        /// </summary>
        private static bool IsMusl
        {
            get
            {
                var rid = RuntimeInformation.RuntimeIdentifier;

                if (rid.Contains("-musl", StringComparison.Ordinal) || rid.StartsWith("alpine", StringComparison.Ordinal))
                {
                    return true;
                }

                if (rid.StartsWith("linux-", StringComparison.Ordinal))
                {
                    // Portable non-musl identifiers are produced only by glibc builds of the runtime.
                    return false;
                }

                try
                {
                    // Inspect the running process, not installed loaders: glibc hosts may also have musl installed.
                    foreach (var mapping in File.ReadLines("/proc/self/maps"))
                    {
                        if (mapping.Contains("ld-musl-", StringComparison.Ordinal) || mapping.Contains("libc.musl-", StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    // Without a readable process map the glibc assets remain the default.
                }

                return false;
            }
        }

        /// <summary>
        /// Routes known HDF5 imports to retained handles and leaves unrelated imports to the runtime.
        /// </summary>
        private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath) => name switch
        {
            Constants.DLLFileName or "hdf5.dll" => GetLibraryHandle(false),
            Constants.HLDLLFileName or "hdf5_hl.dll" => GetLibraryHandle(true),
            _ => IntPtr.Zero
        };

        /// <summary>
        /// Honors the assembly's load context and .deps.json native asset probing when no probed directory has the library.
        /// </summary>
        private static IntPtr LoadDefault(bool high, string rid)
        {
            try
            {
                // This overload does not recurse into SetDllImportResolver.
                return NativeLibrary.Load(high ? Constants.HLDLLFileName : Constants.DLLFileName, typeof(NativeDependencies).Assembly,
                    DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory);
            }
            catch (DllNotFoundException e) when (!high)
            {
                throw new DllNotFoundException($"Cannot load HDF5 for {rid}. Deploy the matching runtimes/{rid}/native assets, " +
                    $"or call NativeDependencies.Configure with their absolute directory. Probed: {string.Join(", ", ProbeDirectories(rid))}", e);
            }
        }

        /// <summary>
        /// Returns the exported address for an optional core function, throwing when the native build omits it.
        /// </summary>
        internal static IntPtr GetOptionalExport(string symbol, ref IntPtr cache)
        {
            var address = System.Threading.Volatile.Read(ref cache);
            if (address != IntPtr.Zero) return address;

            if (!NativeLibrary.TryGetExport(GetLibraryHandle(false), symbol, out address))
            {
                throw new PlatformNotSupportedException($"The loaded HDF5 build does not support {symbol} on {DescribeProcess()}.");
            }

            System.Threading.Volatile.Write(ref cache, address);

            return address;
        }
    }
}
