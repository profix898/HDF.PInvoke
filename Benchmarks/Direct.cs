#if NETFRAMEWORK
using System;
using System.Runtime.InteropServices;

namespace HdfBenchmarks;

/// <summary>Identical pointer-only imports on the Framework CLR for both packages' native libraries.</summary>
internal static unsafe class Direct
{
    /// <summary>Opens a dataset with a pre-encoded name to isolate native lookup cost.</summary>
    [DllImport("hdf5.dll", EntryPoint = "H5Dopen2", CallingConvention = CallingConvention.Cdecl)]
    internal static extern long Open(long file, byte* name, long properties);

    /// <summary>Closes a dataset through the native entry point.</summary>
    [DllImport("hdf5.dll", EntryPoint = "H5Dclose", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int Close(long dataset);

    /// <summary>Reads directly into caller-owned storage.</summary>
    [DllImport("hdf5.dll", EntryPoint = "H5Dread", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int Read(long dataset, long type, long memorySpace, long fileSpace, long properties, IntPtr buffer);

    /// <summary>Releases variable-length data using the matching native library.</summary>
    [DllImport("hdf5.dll", EntryPoint = "H5Dvlen_reclaim", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int Reclaim(long type, long space, long properties, IntPtr buffer);
}
#endif
