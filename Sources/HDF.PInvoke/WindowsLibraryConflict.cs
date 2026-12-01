using System;
using System.Diagnostics;

namespace HDF.PInvoke
{
    /// <summary>Checks which HDF5 core can satisfy the Windows import table of hdf5_hl.dll.</summary>
    internal static class WindowsLibraryConflict
    {
        /// <summary>Rejects ambiguous Windows dependency resolution before loading the high-level library.</summary>
        internal static void CheckCore(IntPtr selectedCore)
        {
            using (var process = Process.GetCurrentProcess())
            {
                foreach (ProcessModule module in process.Modules)
                {
                    using (module)
                    {
                        if (module.BaseAddress != selectedCore && string.Equals(module.ModuleName, "hdf5.dll", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new DllNotFoundException($"Another HDF5 core is already loaded from {module.FileName}. Configure all callers to share one hdf5.dll before loading hdf5_hl.dll, or use separate processes.");
                        }
                    }
                }
            }
        }
    }
}
