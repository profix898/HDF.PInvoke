using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Provides native version checks and rooted library-close callbacks.</summary>
    public unsafe sealed partial class H5
    {
        /// <summary>Retains callback delegates while native HDF5 stores their function pointers.</summary>
        private static readonly List<atclose_t> CloseCallbacks = new List<atclose_t>();

        /// <summary>Receives caller state when HDF5 closes; do not throw through native code.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void atclose_t(IntPtr state);

        /// <summary>Registers a callback retained until a successful H5.close; native callbacks run in reverse registration order.</summary>
        /// <remarks>Explicit H5.close is recommended. With automatic shutdown enabled, registration installs a managed process-exit handler. On .NET Framework, close explicitly if flushing data or running callbacks may exhaust the shared process-exit timeout. Call H5.dont_atexit before any initialization when automatic native shutdown must be disabled. State remains caller-owned; do not recursively close or register callbacks during shutdown.</remarks>
        public static int atclose(atclose_t callback, IntPtr state)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            CallbackRoots.ValidateLifetime(callback);

            lock (CloseCallbacks)
            {
                CloseCallbacks.Add(callback);
                var accepted = false;

                try
                {
                    var result = atclose_native(callback, state);
                    accepted = result >= 0;
                    if (accepted) CallbackRoots.ArmShutdown();

                    return result;
                }
                finally
                {
                    // Failed registration must not leave an otherwise unreferenced delegate rooted.
                    if (!accepted)
                    {
                        CloseCallbacks.RemoveAt(CloseCallbacks.Count - 1);
                    }
                }
            }
        }

        /// <summary>Registers the callback address after establishing its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5atclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int atclose_native(atclose_t callback, IntPtr state);

        /// <summary>Checks native version compatibility using HDF5's native policy.</summary>
        /// <remarks>On a mismatch native HDF5 may terminate the process. Use H5.get_libversion for a nonterminating version comparison; the wrapper loader already checks native major/minor compatibility.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5check_version"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int check_version(uint major, uint minor, uint release);
    }
}

