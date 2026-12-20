using System;
using System.IO;
using System.Runtime.InteropServices;
#if NETSTANDARD2_0
using NativeLibrary = HDF.PInvoke.LegacyNativeLibrary;
#else
using System.Diagnostics.CodeAnalysis;
#endif

namespace HDF.PInvoke.Filters;

/// <summary>Owns the process-lifetime registration state for one packaged filter.</summary>
internal sealed class FilterPlugin
{
    private readonly H5Z.filter_t id;
    private readonly string moduleName;
    private readonly int version;

    // HDF5 borrows code and data from this module. Retain one native reference across H5.close().
    private readonly object sync = new();
    private IntPtr descriptor;

    /// <summary>Pairs a native module with its expected HDF5 descriptor.</summary>
    internal FilterPlugin(H5Z.filter_t id, string name, int version = H5Z.CLASS_T_VERS)
    {
        this.id = id;
        moduleName = "H5Z" + name;
        this.version = version;
    }

    /// <summary>Registers the plugin for reading and writing in the active HDF5 instance.</summary>
    /// <remarks>Call before opening compressed datasets and again after H5.close(). Each call replaces any other filter with this ID.</remarks>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    internal int Register()
    {
        lock (sync)
        {
            // Load the core first so the plugin's native HDF5 imports use that same instance.
            if (H5.open() < 0) return -1;

            if (descriptor != IntPtr.Zero)
            {
                // Replace the entry unconditionally. An availability query can load another plugin from HDF5's search path.
                return H5Z.register(descriptor);
            }

            // The Windows loader resolves the plugin's hdf5.dll import by module name.
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                WindowsLibraryConflict.CheckCore(IntPtr.Zero, moduleName + ".dll");
            }

            IntPtr module = LoadPlugin();
            try
            {
                IntPtr info = GetDescriptor(module);
                int status = H5Z.register(info);

                // A successful registration keeps the native module alive across HDF5 restarts.
                if (status >= 0) descriptor = info;

                return status;
            }
            finally
            {
                if (descriptor == IntPtr.Zero) NativeLibrary.Free(module);
            }
        }
    }

    /// <summary>Passes the codec parameters in HDF5 client-data order.</summary>
    internal int Configure(long properties, uint flags, params uint[] values)
    {
        int status = Register();
        return status < 0 ? status : H5P.set_filter(properties, id, flags, (IntPtr)values.Length, values);
    }

    /// <summary>Resolves native assets beside the loaded core, from the package layout or from the application's native search directories.</summary>
#if !NETSTANDARD2_0
    [UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Bundled assemblies fall back to the application base and runtime native asset resolver.")]
#endif
    private IntPtr LoadPlugin()
    {
        string rid = NativeDependencies.RuntimeIdentifier;
        string name = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? moduleName + ".dll" :
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? $"lib{moduleName}.dylib" : $"lib{moduleName}.so";

        // A private core directory takes precedence, so its plugins stay matched to its core.
        string? core = NativeDependencies.LoadedDirectory;
        if (core != null)
        {
            string path = Path.Combine(core, name);
            if (File.Exists(path)) return NativeLibrary.Load(path);
        }

        foreach (string? root in new[] { Path.GetDirectoryName(typeof(FilterPlugin).Assembly.Location), AppContext.BaseDirectory })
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
        return NativeLibrary.Load(name, typeof(FilterPlugin).Assembly, DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory);
#endif
    }

    /// <summary>Checks the plugin type, versioned descriptor and codec before passing any pointers to HDF5.</summary>
    private unsafe IntPtr GetDescriptor(IntPtr module)
    {
        var type = (delegate* unmanaged[Cdecl]<H5PL.type_t>)NativeLibrary.GetExport(module, "H5PLget_plugin_type");
        var info = (delegate* unmanaged[Cdecl]<IntPtr>)NativeLibrary.GetExport(module, "H5PLget_plugin_info");
        if (type() != H5PL.type_t.TYPE_FILTER) throw new InvalidDataException("Expected an HDF5 filter plugin.");

        // Both descriptor versions start with four 32-bit fields followed by four pointers.
        int callbackOffset = 4 * sizeof(int) + 3 * sizeof(void*);
        IntPtr value = info();
        if (value == IntPtr.Zero || Marshal.ReadInt32(value) != version ||
            Marshal.ReadInt32(value, 4) != (int)id ||
            Marshal.ReadInt32(value, 8) == 0 || Marshal.ReadInt32(value, 12) == 0 ||
            Marshal.ReadIntPtr(value, callbackOffset) == IntPtr.Zero)
        {
            throw new InvalidDataException($"Expected {id} descriptor version {version} with encoding and decoding.");
        }

        return value;
    }
}
