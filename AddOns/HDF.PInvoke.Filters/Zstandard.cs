using System;
using System.IO;
using System.Runtime.InteropServices;
#if NETSTANDARD2_0
using NativeLibrary = HDF.PInvoke.LegacyNativeLibrary;
#else
using System.Diagnostics.CodeAnalysis;
#endif

namespace HDF.PInvoke.Filters;

/// <summary>Registers the bundled Zstandard plugin and configures HDF5 filter 32015.</summary>
public static class Zstandard
{
    // HDF5 borrows code and data from this module. Retain one native reference across H5.close().
    private static readonly object Sync = new object();
    private static IntPtr descriptor;

    /// <summary>Registers the plugin for reading and writing in the active HDF5 instance.</summary>
    /// <remarks>Call before opening compressed datasets and again after H5.close(). The first call replaces any existing filter with ID 32015.</remarks>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    public static int Register()
    {
        lock (Sync)
        {
            // Load the core first so the plugin's native HDF5 imports use that same instance.
            if (H5.open() < 0) return -1;

            if (descriptor != IntPtr.Zero)
            {
                return H5Z.filter_avail(H5Z.filter_t.ZSTD) > 0 ? 0 : H5Z.register(descriptor);
            }

            IntPtr module = LoadPlugin();
            try
            {
                IntPtr info = GetDescriptor(module);
                int status = H5Z.register(info);
                if (status >= 0) descriptor = info;
                return status;
            }
            finally
            {
                if (descriptor == IntPtr.Zero) NativeLibrary.Free(module);
            }
        }
    }

    /// <summary>Registers Zstandard and adds it as a mandatory filter on a chunked dataset creation property list.</summary>
    /// <param name="creationProperties">A dataset creation property list with chunking enabled.</param>
    /// <param name="level">Zstandard compression level. Zero selects the library default. Negative levels favor speed.</param>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The level is outside the supported range of -131072 through 22.</exception>
    public static int SetFilter(long creationProperties, int level = 3)
    {
        if (level < -131072 || level > 22) throw new ArgumentOutOfRangeException(nameof(level));

        int status = Register();
        if (status < 0) return status;

        // HDF5 stores the signed Zstd level as a 32-bit unsigned client parameter.
        return H5P.set_filter(creationProperties, H5Z.filter_t.ZSTD, H5Z.FLAG_MANDATORY, (IntPtr)1, new[] { unchecked((uint)level) });
    }

    /// <summary>Resolves native assets from the package layout or the application's native search directories.</summary>
#if !NETSTANDARD2_0
    [UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Bundled assemblies fall back to the application base and runtime native asset resolver.")]
#endif
    private static IntPtr LoadPlugin()
    {
        string rid = NativeDependencies.RuntimeIdentifier;
        string name = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "H5Zzstd.dll" :
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "libH5Zzstd.dylib" : "libH5Zzstd.so";

        foreach (string? root in new[] { Path.GetDirectoryName(typeof(Zstandard).Assembly.Location), AppContext.BaseDirectory })
        {
            if (string.IsNullOrEmpty(root)) continue;

            string path = Path.Combine(root!, "runtimes", rid, "native", name);
            if (File.Exists(path)) return NativeLibrary.Load(path);

            path = Path.Combine(root!, name);
            if (File.Exists(path)) return NativeLibrary.Load(path);
        }

#if NETSTANDARD2_0
        throw new DllNotFoundException($"Could not find {name} for {rid} beside the application or in runtimes/{rid}/native.");
#else
        return NativeLibrary.Load(name, typeof(Zstandard).Assembly, DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory);
#endif
    }

    /// <summary>Checks the plugin type, versioned descriptor and codec before passing any pointers to HDF5.</summary>
    private static unsafe IntPtr GetDescriptor(IntPtr module)
    {
        var type = (delegate* unmanaged[Cdecl]<H5PL.type_t>)NativeLibrary.GetExport(module, "H5PLget_plugin_type");
        var info = (delegate* unmanaged[Cdecl]<IntPtr>)NativeLibrary.GetExport(module, "H5PLget_plugin_info");
        if (type() != H5PL.type_t.TYPE_FILTER) throw new InvalidDataException("Expected an HDF5 filter plugin.");

        IntPtr value = info();
        if (value == IntPtr.Zero || Marshal.ReadInt32(value) != H5Z.CLASS_T_VERS_3 ||
            Marshal.ReadInt32(value, 4) != (int)H5Z.filter_t.ZSTD ||
            Marshal.ReadInt32(value, 8) == 0 || Marshal.ReadInt32(value, 12) == 0)
        {
            throw new InvalidDataException("Expected a version-three Zstandard filter with encoding and decoding.");
        }

        return value;
    }
}
