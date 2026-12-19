using System;
using System.Diagnostics;

namespace HDF.PInvoke
{
    /// <summary>Checks which HDF5 core can satisfy the Windows imports of a dependent module.</summary>
    internal static class WindowsLibraryConflict
    {
        /// <summary>Rejects ambiguous Windows dependency resolution before loading a dependent module.</summary>
        /// <param name="selectedCore">The selected handle, or zero to require a single loaded core without accessing its handle.</param>
        /// <param name="moduleName">The dependent library being loaded.</param>
        internal static void CheckCore(IntPtr selectedCore, string moduleName = "hdf5_hl.dll")
        {
            using (var process = Process.GetCurrentProcess())
            {
                foreach (ProcessModule module in process.Modules)
                {
                    using (module)
                    {
                        if (!string.Equals(module.ModuleName, "hdf5.dll", StringComparison.OrdinalIgnoreCase)) continue;

                        // The separate filter assembly can check uniqueness without borrowing a private core handle.
                        if (selectedCore == IntPtr.Zero) selectedCore = module.BaseAddress;
                        if (module.BaseAddress != selectedCore)
                        {
                            throw new DllNotFoundException($"Multiple HDF5 cores are loaded, including {module.FileName}. Configure all callers to share one hdf5.dll before loading {moduleName}, or use separate processes.");
                        }
                    }
                }
            }
        }
    }
}
