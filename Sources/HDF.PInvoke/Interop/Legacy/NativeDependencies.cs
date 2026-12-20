using System;
using System.IO;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    // Resolves generated bindings explicitly on runtimes without NativeLibrary.
    public static partial class NativeDependencies
    {
        private static bool IsWindows => LegacyNativeLibrary.IsWindows;

        private static bool IsMacOS => LegacyNativeLibrary.IsMacOS;

        private static bool IsMusl => LegacyNativeLibrary.IsMusl;

        /// <summary>
        /// Reports a missing deployment, since this target has no runtime asset resolver to fall back to.
        /// </summary>
        private static IntPtr LoadDefault(bool high, string rid) =>
            throw new DllNotFoundException($"Cannot load HDF5 for {rid}. Deploy runtimes/{rid}/native beside the managed assembly, " +
                $"or configure an absolute native directory. Probed: {string.Join(", ", ProbeDirectories(rid))}");

        // Full paths only: Path.IsPathRooted also accepts drive-relative Windows paths.
        /// <summary>
        /// Checks for a fully qualified path, rejecting Windows drive-relative and root-relative paths.
        /// </summary>
        private static bool IsAbsolutePath(string path) => !string.IsNullOrEmpty(path) &&
            Path.IsPathRooted(path) && (!LegacyNativeLibrary.IsWindows ||
                path.StartsWith(@"\\", StringComparison.Ordinal) ||
                (path.Length >= 3 && path[1] == ':' && (path[2] == '\\' || path[2] == '/')));

        /// <summary>
        /// Creates a typed delegate for a required export from the selected native library.
        /// </summary>
        internal static T GetFunction<T>(string library, string symbol) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(LegacyNativeLibrary.GetExport(
                GetLibraryHandle(library == Constants.HLDLLFileName), symbol));

        /// <summary>
        /// Returns the address of a required export from the selected native library.
        /// </summary>
        internal static IntPtr GetExport(string library, string symbol) =>
            LegacyNativeLibrary.GetExport(GetLibraryHandle(library == Constants.HLDLLFileName), symbol);

        /// <summary>
        /// Returns a typed delegate for an optional core export, throwing when the native build omits it.
        /// </summary>
        internal static T GetOptionalFunction<T>(string symbol, ref T? cache) where T : Delegate
        {
            var cached = System.Threading.Volatile.Read(ref cache);
            if (cached != null) return cached;

            if (!LegacyNativeLibrary.TryGetExport(GetLibraryHandle(false), symbol, out var address))
            {
                throw new PlatformNotSupportedException($"The loaded HDF5 build does not support {symbol} on {DescribeProcess()}.");
            }

            var function = Marshal.GetDelegateForFunctionPointer<T>(address);

            return System.Threading.Interlocked.CompareExchange(ref cache, function, null) ?? function;
        }
    }
}
