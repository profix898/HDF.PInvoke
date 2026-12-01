using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Provides additional HDF5 2.3 H5P operations.</summary>
    public unsafe sealed partial class H5P
    {
        /// <summary>Caches the optional H5Pset_io_threads export after successful resolution.</summary>
#if NETSTANDARD2_0
        private static set_io_threads_delegate? H5Pset_io_threadsCache;
#else
        private static IntPtr H5Pset_io_threadsCache;
#endif

        /// <summary>Caches the optional H5Pget_io_threads export after successful resolution.</summary>
#if NETSTANDARD2_0
        private static get_io_threads_delegate? H5Pget_io_threadsCache;
#else
        private static IntPtr H5Pget_io_threadsCache;
#endif

        /// <summary>Allows or disables internal threaded chunk reads for this dataset transfer property list.</summary>
        /// <param name="transfer">Dataset transfer property list identifier.</param>
        /// <param name="enabled">Zero disables internal threading. One allows it when a worker pool is configured.</param>
        /// <returns>A nonnegative status on success.</returns>
        /// <exception cref="PlatformNotSupportedException">The native HDF5 build omits internal thread support.</exception>
        public static int set_io_threads(long transfer, byte enabled)
        {
            enabled = enabled == 0 ? (byte)0 : (byte)1;
#if NETSTANDARD2_0
            return NativeDependencies.GetOptionalFunction<set_io_threads_delegate>("H5Pset_io_threads", ref H5Pset_io_threadsCache)(transfer, enabled);
#else
            var function = (delegate* unmanaged[Cdecl]<long, byte, int>)NativeDependencies.GetOptionalExport("H5Pset_io_threads", ref H5Pset_io_threadsCache);

            return function(transfer, enabled);
#endif
        }

#if NETSTANDARD2_0
        /// <summary>Calls the optional H5Pset_io_threads export using the native C calling convention.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int set_io_threads_delegate(long transfer, byte enabled);
#endif

        /// <summary>Reads the internal threaded I/O setting for a dataset transfer property list.</summary>
        /// <param name="transfer">Dataset transfer property list identifier.</param>
        /// <param name="enabled">Receives zero when disabled and one when enabled.</param>
        /// <returns>A nonnegative status on success.</returns>
        /// <exception cref="PlatformNotSupportedException">The native HDF5 build omits internal thread support.</exception>
        public static int get_io_threads(long transfer, out byte enabled)
        {
            enabled = 0;
#if NETSTANDARD2_0
            return NativeDependencies.GetOptionalFunction<get_io_threads_delegate>("H5Pget_io_threads", ref H5Pget_io_threadsCache)(transfer, ref enabled);
#else
            var function = (delegate* unmanaged[Cdecl]<long, byte*, int>)NativeDependencies.GetOptionalExport("H5Pget_io_threads", ref H5Pget_io_threadsCache);

            fixed (byte* result = &enabled)
            {
                return function(transfer, result);
            }
#endif
        }

#if NETSTANDARD2_0
        /// <summary>Calls the optional H5Pget_io_threads export using the native C calling convention.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int get_io_threads_delegate(long transfer, ref byte enabled);
#endif

        /// <summary>Sets file-locking policy using one-byte C booleans (zero or one).</summary>
        public static int set_file_locking(long access, byte useLocking, byte ignoreWhenDisabled)
        {
            return set_file_locking_native(access, useLocking == 0 ? (byte)0 : (byte)1, ignoreWhenDisabled == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_file_locking"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int set_file_locking_native(long access, byte useLocking, byte ignoreWhenDisabled);

        /// <summary>Gets file-locking policy; environment overrides may take precedence when opening a file.</summary>
        public static int get_file_locking(long access, out byte useLocking, out byte ignoreWhenDisabled)
        {
            useLocking = default;
            ignoreWhenDisabled = default;

            return get_file_locking_native(access, ref useLocking, ref ignoreWhenDisabled);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_file_locking"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_file_locking_native(long access, ref byte useLocking, ref byte ignoreWhenDisabled);

        /// <summary>Gets whether metadata cache entries are evicted when objects close.</summary>
        public static int get_evict_on_close(long access, out byte evict)
        {
            evict = default;

            return get_evict_on_close_native(access, ref evict);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_evict_on_close"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_evict_on_close_native(long access, ref byte evict);

        /// <summary>Sets the requested selection-I/O mode on a dataset-transfer property list.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_selection_io"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int set_selection_io(long transfer, H5D.selection_io_mode_t mode);

        /// <summary>Gets the requested selection-I/O mode.</summary>
        public static int get_selection_io(long transfer, out H5D.selection_io_mode_t mode)
        {
            mode = default;

            return get_selection_io_native(transfer, ref mode);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_selection_io"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_selection_io_native(long transfer, ref H5D.selection_io_mode_t mode);

        /// <summary>Gets the bitmask of I/O strategies used by the last transfer.</summary>
        public static int get_actual_selection_io_mode(long transfer, out uint mode)
        {
            mode = default;

            return get_actual_selection_io_mode_native(transfer, ref mode);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_actual_selection_io_mode"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_actual_selection_io_mode_native(long transfer, ref uint mode);

        /// <summary>Gets the bitmask explaining why selection I/O was not used.</summary>
        public static int get_no_selection_io_cause(long transfer, out uint cause)
        {
            cause = default;

            return get_no_selection_io_cause_native(transfer, ref cause);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_no_selection_io_cause"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_no_selection_io_cause_native(long transfer, ref uint cause);

        /// <summary>Sets whether native writes may modify the caller's buffer; zero disables this optimization.</summary>
        public static int set_modify_write_buf(long transfer, byte allowModification)
        {
            return set_modify_write_buf_native(transfer, allowModification == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_modify_write_buf"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int set_modify_write_buf_native(long transfer, byte allowModification);

        /// <summary>Gets whether native writes may modify the caller's buffer.</summary>
        public static int get_modify_write_buf(long transfer, out byte allowModification)
        {
            allowModification = default;

            return get_modify_write_buf_native(transfer, ref allowModification);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_modify_write_buf"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_modify_write_buf_native(long transfer, ref byte allowModification);

    }
}

