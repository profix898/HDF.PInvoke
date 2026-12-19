/* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
 * Copyright by The HDF Group.                                               *
 * Copyright by the Board of Trustees of the University of Illinois.         *
 * All rights reserved.                                                      *
 *                                                                           *
 * This file is part of HDF.PInvoke. Copyright notices and redistribution
 * terms for the wrapper and its native dependencies are in LICENSE.txt
 * at the repository and package root.
 * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * */

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using haddr_t = System.UInt64;
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using hssize_t = System.Int64;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides HDF5 library initialization, version, memory, and diagnostic functions.
    /// </summary>
    public unsafe sealed partial class H5
    {
        /// <summary>Creates a stateless H5 instance for compatibility. Call the API directly through <see cref="H5"/>.</summary>
        public H5() { }

        /// <summary>
        /// The sentinel representing an undefined native size.
        /// </summary>
        public const hsize_t HSIZE_UNDEF = unchecked((hsize_t)(hssize_t)(-1));

        /// <summary>
        /// The sentinel representing an undefined file address.
        /// </summary>
        public const hsize_t HADDR_UNDEF = unchecked((haddr_t)(Int64)(-1));

        /// <summary>
        /// The largest valid file address below the undefined-address sentinel.
        /// </summary>
        public const hsize_t HADDR_MAX = HADDR_UNDEF - 1;

        /// <summary>
        /// Common iteration orders
        /// </summary>
        public enum iter_order_t : int
        {
            /// <summary>
            /// Unknown order [value = -1].
            /// </summary>
            UNKNOWN = -1,

            /// <summary>
            /// Increasing order [value = 0].
            /// </summary>
            INC,

            /// <summary>
            /// Decreasing order [value = 1].
            /// </summary>
            DEC,

            /// <summary>
            /// No particular order, whatever is fastest [value = 2].
            /// </summary>
            NATIVE,

            /// <summary>
            /// Number of iteration orders [value = 3].
            /// </summary>
            N
        }

        /// <summary>
        /// Iteration callback values
        /// (Actually, any postive value will cause the iterator to stop and
        /// pass back that positive value to the function that called the
        /// iterator)
        /// </summary>
        public enum H5IterationResult : int
        {
            /// <summary>
            /// Failure [value = -1].
            /// </summary>
            FAILURE = -1,

            /// <summary>
            /// Success and continue [value = 0].
            /// </summary>
            CONT = 0,

            /// <summary>
            /// Success and stop [value = 1].
            /// </summary>
            STOP = 1
        }

        /// <summary>
        /// The types of indices on links in groups/attributes on objects.
        /// Primarily used for "[do] [foo] by index" routines and for iterating
        /// over links in groups/attributes on objects.
        /// </summary>
        public enum index_t : int
        {
            /// <summary>
            /// Unknown index type [value = -1].
            /// </summary>
            UNKNOWN = -1,

            /// <summary>
            /// Index on names [value = 0].
            /// </summary>
            NAME,

            /// <summary>
            /// Index on creation order [value = 1].
            /// </summary>
            CRT_ORDER,

            /// <summary>
            /// Number of indices defined [value = 2].
            /// </summary>
            N
        };

        /// <summary>
        /// Storage info struct used by H5O_info_t and H5F_info_t
        /// </summary>
        public struct ih_info_t
        {
            /// <summary>
            /// btree and/or list
            /// </summary>
            public hsize_t index_size;

            /// <summary>
            /// The number of bytes occupied by the associated heap.
            /// </summary>
            public hsize_t heap_size;
        }

        /// <summary>
        /// Allocates memory that will later be freed internally by the HDF5
        /// Library.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html
        /// </summary>
        /// <param name="size">
        /// Specifies the size in bytes of the buffer to be allocated.
        /// </param>
        /// <param name="clear">
        /// Specifies whether the new buffer is to be initialized to 0 (zero).
        /// </param>
        /// <returns>
        /// On success, returns pointer to newly allocated buffer or returns
        /// NULL if size is 0 (zero). Returns NULL on failure.
        /// </returns>
        public static IntPtr allocate_memory(IntPtr size, hbool_t clear)
        {
            return allocate_memory_native(size, clear == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5allocate_memory"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial IntPtr allocate_memory_native(IntPtr size, hbool_t clear);

        /// <summary>
        /// Flushes all data to disk, closes all open identifiers, and cleans
        /// up memory.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html
        /// </summary>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        /// <remarks>Also releases managed roots for user-defined link and filter registrations, error handlers, event-set callbacks, identifier-type release callbacks and datatype conversion functions after native shutdown succeeds. Coordinate shutdown with every user of HDF5 in the process.</remarks>
        public static herr_t close()
        {
            var status = CloseNative();

            if (status >= 0)
            {
                LinkClassRegistry.Clear();
                FilterClassRegistry.Clear();
                CallbackRoots.Clear();

                lock (CloseCallbacks)
                {
                    CloseCallbacks.Clear();
                }
            }

            return status;
        }

        /// <summary>
        /// Invokes the native <c>H5close</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5close"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t CloseNative();

        /// <summary>
        /// Instructs library not to install atexit cleanup routine.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html
        /// </summary>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        public static herr_t dont_atexit()
        {
            return NativeDependencies.DisableAutomaticShutdown();
        }

        /// <summary>
        /// Frees memory allocated by the HDF5 Library.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#ga71872bf6445cba956da86d4762b662cf
        /// </summary>
        /// <param name="buf">
        /// Buffer to be freed. Can be NULL.
        /// </param>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5free_memory"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t free_memory(IntPtr buf);

        /// <summary>
        /// Garbage collects on all free-lists of all types.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#gae511943bcb837a52a012a3a5dd7b90ef
        /// </summary>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5garbage_collect"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t garbage_collect();

        /// <summary>
        /// Returns the HDF library release number.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#gaf87da966fdf896ec7bca794e21d4ab0a
        /// </summary>
        /// <param name="majnum">
        /// The major version of the library.
        /// </param>
        /// <param name="minnum">
        /// The minor version of the library.
        /// </param>
        /// <param name="relnum">
        /// The release number of the library.
        /// </param>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5get_libversion"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_libversion
            (ref uint majnum, ref uint minnum, ref uint relnum);

        /// <summary>
        /// Determine whether the HDF5 Library was built with the thread-safety
        /// feature enabled.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#gaae7a734fe6c8080bff45b9142a173bc5
        /// </summary>
        /// <param name="is_ts">
        /// Boolean value indicating whether the library was built with
        /// thread-safety enabled.
        /// </param>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5is_library_threadsafe"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t is_library_threadsafe(ref hbool_t is_ts);

        /// <summary>
        /// Initializes the HDF5 library.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#ga27fa33dc262dda95c5aa8df533837480
        /// </summary>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5open"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t open();

        /// <summary>
        /// Resizes and possibly re-allocates memory that will later be freed
        /// internally by the HDF5 Library.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#gab8024266aca102414ba2960e27ddb7c2
        /// </summary>
        /// <param name="mem">
        /// Pointer to a buffer to be resized. May be NULL.
        /// </param>
        /// <param name="size">
        /// New size of the buffer, in bytes.
        /// </param>
        /// <returns>
        /// On success, returns pointer to resized or reallocated buffer or
        /// returns NULL if size is 0 (zero). Returns NULL on failure.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5resize_memory"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr resize_memory(IntPtr mem, IntPtr size);

        /// <summary>
        /// Sets free-list size limits.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5.html#gaa3f78b24b8a1ff4168db2b7ddca21545
        /// </summary>
        /// <param name="reg_global_lim">
        /// The cumulative limit, in bytes, on memory used for all regular
        /// free lists. (Default: 1MB)
        /// </param>
        /// <param name="reg_list_lim">
        /// The limit, in bytes, on memory used for each regular free list.
        /// (Default: 64KB)
        /// </param>
        /// <param name="arr_global_lim">
        /// The cumulative limit, in bytes, on memory used for all array
        /// free lists.(Default: 4MB)
        /// </param>
        /// <param name="arr_list_lim">
        /// The limit, in bytes, on memory used for each array free list.
        /// (Default: 256KB)
        /// </param>
        /// <param name="blk_global_lim">
        /// The cumulative limit, in bytes, on memory used for all block
        /// free lists and, separately, for all factory free lists.
        /// (Default: 16MB)
        /// </param>
        /// <param name="blk_list_lim">
        /// The limit, in bytes, on memory used for each block or factory
        /// free list. (Default: 1MB)
        /// </param>
        /// <returns>
        /// Returns a non-negative value if successful; otherwise returns a
        /// negative value.
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5set_free_list_limits"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_free_list_limits
            (int reg_global_lim, int reg_list_lim, int arr_global_lim, int arr_list_lim, int blk_global_lim, int blk_list_lim);
    }
}
