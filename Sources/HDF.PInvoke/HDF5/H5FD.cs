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

using herr_t = System.Int32;
using hsize_t = System.UInt64;
using size_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Defines native HDF5 virtual-file-driver types and constants.
    /// </summary>
    public unsafe sealed partial class H5FD
    {
        /// <summary>Creates a stateless H5FD instance for compatibility. Call the API directly through <see cref="H5FD"/>.</summary>
        public H5FD() { }

        /// <summary>Native <c>H5FD_FEAT_AGGREGATE_METADATA</c> value.</summary>
        public const ulong FEAT_AGGREGATE_METADATA = 0x00000001;

        /// <summary>Native <c>H5FD_FEAT_ACCUMULATE_METADATA_WRITE</c> value.</summary>
        public const ulong FEAT_ACCUMULATE_METADATA_WRITE = 0x00000002;

        /// <summary>Native <c>H5FD_FEAT_ACCUMULATE_METADATA_READ</c> value.</summary>
        public const ulong FEAT_ACCUMULATE_METADATA_READ = 0x00000004;

        /// <summary>Native <c>H5FD_FEAT_ACCUMULATE_METADATA</c> value.</summary>
        public const ulong FEAT_ACCUMULATE_METADATA = (FEAT_ACCUMULATE_METADATA_WRITE | FEAT_ACCUMULATE_METADATA_READ);

        /// <summary>Native <c>H5FD_FEAT_DATA_SIEVE</c> value.</summary>
        public const ulong FEAT_DATA_SIEVE = 0x00000008;

        /// <summary>Native <c>H5FD_FEAT_AGGREGATE_SMALLDATA</c> value.</summary>
        public const ulong FEAT_AGGREGATE_SMALLDATA = 0x00000010;

        /// <summary>Native <c>H5FD_FEAT_IGNORE_DRVRINFO</c> value.</summary>
        public const ulong FEAT_IGNORE_DRVRINFO = 0x00000020;

        /// <summary>Native <c>H5FD_FEAT_DIRTY_DRVRINFO_LOAD</c> value.</summary>
        public const ulong FEAT_DIRTY_DRVRINFO_LOAD = 0x00000040;

        /// <summary>Native <c>H5FD_FEAT_POSIX_COMPAT_HANDLE</c> value.</summary>
        public const ulong FEAT_POSIX_COMPAT_HANDLE = 0x00000080;

        /// <summary>Native <c>H5FD_FEAT_HAS_MPI</c> value.</summary>
        public const ulong FEAT_HAS_MPI = 0x00000100;

        /// <summary>Native <c>H5FD_FEAT_ALLOCATE_EARLY</c> value.</summary>
        public const ulong FEAT_ALLOCATE_EARLY = 0x00000200;

        /// <summary>Native <c>H5FD_FEAT_ALLOW_FILE_IMAGE</c> value.</summary>
        public const ulong FEAT_ALLOW_FILE_IMAGE = 0x00000400;

        /// <summary>Native <c>H5FD_FEAT_CAN_USE_FILE_IMAGE_CALLBACKS</c> value.</summary>
        public const ulong FEAT_CAN_USE_FILE_IMAGE_CALLBACKS = 0x00000800;

        /// <summary>Native <c>H5FD_FEAT_SUPPORTS_SWMR_IO</c> value.</summary>
        public const ulong FEAT_SUPPORTS_SWMR_IO = 0x00001000;

        /// <summary>Native <c>H5FD_FEAT_USE_ALLOC_SIZE</c> value.</summary>
        public const ulong FEAT_USE_ALLOC_SIZE = 0x00002000;

        /// <summary>Native <c>H5FD_FEAT_PAGED_AGGR</c> value.</summary>
        public const ulong FEAT_PAGED_AGGR = 0x00004000;

        /// <summary>Native <c>H5FD_FEAT_DEFAULT_VFD_COMPATIBLE</c> value.</summary>
        public const ulong FEAT_DEFAULT_VFD_COMPATIBLE = 0x00008000;

        /// <summary>Native <c>H5FD_FEAT_MEMMANAGE</c> value.</summary>
        public const ulong FEAT_MEMMANAGE = 0x00010000;

        /// <summary>Native <c>H5FD_FEAT_READWRITE_NO_H5_CALLS</c> value.</summary>
        public const ulong FEAT_READWRITE_NO_H5_CALLS = 0x00020000;

        /// <summary>Native <c>H5FD_LOG_VALUE</c> value.</summary>
        public const int LOG_VALUE = VFD_LOG;

        /// <summary>Native <c>H5FD_LOG_TRUNCATE</c> value.</summary>
        public const ulong LOG_TRUNCATE = 0x00000001;

        /// <summary>Native <c>H5FD_LOG_META_IO</c> value.</summary>
        public const ulong LOG_META_IO = (LOG_TRUNCATE);

        /// <summary>Native <c>H5FD_LOG_LOC_READ</c> value.</summary>
        public const ulong LOG_LOC_READ = 0x00000002;

        /// <summary>Native <c>H5FD_LOG_LOC_WRITE</c> value.</summary>
        public const ulong LOG_LOC_WRITE = 0x00000004;

        /// <summary>Native <c>H5FD_LOG_LOC_SEEK</c> value.</summary>
        public const ulong LOG_LOC_SEEK = 0x00000008;

        /// <summary>Native <c>H5FD_LOG_LOC_IO</c> value.</summary>
        public const ulong LOG_LOC_IO = (LOG_LOC_READ | LOG_LOC_WRITE | LOG_LOC_SEEK);

        /// <summary>Native <c>H5FD_LOG_FILE_READ</c> value.</summary>
        public const ulong LOG_FILE_READ = 0x00000010;

        /// <summary>Native <c>H5FD_LOG_FILE_WRITE</c> value.</summary>
        public const ulong LOG_FILE_WRITE = 0x00000020;

        /// <summary>Native <c>H5FD_LOG_FILE_IO</c> value.</summary>
        public const ulong LOG_FILE_IO = (LOG_FILE_READ | LOG_FILE_WRITE);

        /// <summary>Native <c>H5FD_LOG_FLAVOR</c> value.</summary>
        public const ulong LOG_FLAVOR = 0x00000040;

        /// <summary>Native <c>H5FD_LOG_NUM_READ</c> value.</summary>
        public const ulong LOG_NUM_READ = 0x00000080;

        /// <summary>Native <c>H5FD_LOG_NUM_WRITE</c> value.</summary>
        public const ulong LOG_NUM_WRITE = 0x00000100;

        /// <summary>Native <c>H5FD_LOG_NUM_SEEK</c> value.</summary>
        public const ulong LOG_NUM_SEEK = 0x00000200;

        /// <summary>Native <c>H5FD_LOG_NUM_TRUNCATE</c> value.</summary>
        public const ulong LOG_NUM_TRUNCATE = 0x00000400;

        /// <summary>Native <c>H5FD_LOG_NUM_IO</c> value.</summary>
        public const ulong LOG_NUM_IO = (LOG_NUM_READ | LOG_NUM_WRITE | LOG_NUM_SEEK | LOG_NUM_TRUNCATE);

        /// <summary>Native <c>H5FD_LOG_TIME_OPEN</c> value.</summary>
        public const ulong LOG_TIME_OPEN = 0x00000800;

        /// <summary>Native <c>H5FD_LOG_TIME_STAT</c> value.</summary>
        public const ulong LOG_TIME_STAT = 0x00001000;

        /// <summary>Native <c>H5FD_LOG_TIME_READ</c> value.</summary>
        public const ulong LOG_TIME_READ = 0x00002000;

        /// <summary>Native <c>H5FD_LOG_TIME_WRITE</c> value.</summary>
        public const ulong LOG_TIME_WRITE = 0x00004000;

        /// <summary>Native <c>H5FD_LOG_TIME_SEEK</c> value.</summary>
        public const ulong LOG_TIME_SEEK = 0x00008000;

        /// <summary>Native <c>H5FD_LOG_TIME_TRUNCATE</c> value.</summary>
        public const ulong LOG_TIME_TRUNCATE = 0x00010000;

        /// <summary>Native <c>H5FD_LOG_TIME_CLOSE</c> value.</summary>
        public const ulong LOG_TIME_CLOSE = 0x00020000;

        /// <summary>Native <c>H5FD_LOG_TIME_IO</c> value.</summary>
        public const ulong LOG_TIME_IO = (LOG_TIME_OPEN | LOG_TIME_STAT | LOG_TIME_READ | LOG_TIME_WRITE | LOG_TIME_SEEK | LOG_TIME_TRUNCATE | LOG_TIME_CLOSE);

        /// <summary>Native <c>H5FD_LOG_ALLOC</c> value.</summary>
        public const ulong LOG_ALLOC = 0x00040000;

        /// <summary>Native <c>H5FD_LOG_FREE</c> value.</summary>
        public const ulong LOG_FREE = 0x00080000;

        /// <summary>Native <c>H5FD_LOG_ALL</c> value.</summary>
        public const ulong LOG_ALL = (LOG_FREE | LOG_ALLOC | LOG_TIME_IO | LOG_NUM_IO | LOG_FLAVOR | LOG_FILE_IO | LOG_LOC_IO | LOG_META_IO);

        /// <summary>Driver class value for <c>H5_VFD_INVALID</c>.</summary>
        public const int VFD_INVALID = -1;

        /// <summary>Driver class value for <c>H5_VFD_SEC2</c>.</summary>
        public const int VFD_SEC2 = 0;

        /// <summary>Driver class value for <c>H5_VFD_CORE</c>.</summary>
        public const int VFD_CORE = 1;

        /// <summary>Driver class value for <c>H5_VFD_LOG</c>.</summary>
        public const int VFD_LOG = 2;

        /// <summary>Driver class value for <c>H5_VFD_FAMILY</c>.</summary>
        public const int VFD_FAMILY = 3;

        /// <summary>Driver class value for <c>H5_VFD_MULTI</c>.</summary>
        public const int VFD_MULTI = 4;

        /// <summary>Driver class value for <c>H5_VFD_STDIO</c>.</summary>
        public const int VFD_STDIO = 5;

        /// <summary>Driver class value for <c>H5_VFD_SPLITTER</c>.</summary>
        public const int VFD_SPLITTER = 6;

        /// <summary>Driver class value for <c>H5_VFD_MPIO</c>.</summary>
        public const int VFD_MPIO = 7;

        /// <summary>Driver class value for <c>H5_VFD_DIRECT</c>.</summary>
        public const int VFD_DIRECT = 8;

        /// <summary>Driver class value for <c>H5_VFD_MIRROR</c>.</summary>
        public const int VFD_MIRROR = 9;

        /// <summary>Driver class value for <c>H5_VFD_HDFS</c>.</summary>
        public const int VFD_HDFS = 10;

        /// <summary>Driver class value for <c>H5_VFD_ROS3</c>.</summary>
        public const int VFD_ROS3 = 11;

        /// <summary>Driver class value for <c>H5_VFD_SUBFILING</c>.</summary>
        public const int VFD_SUBFILING = 12;

        /// <summary>Driver class value for <c>H5_VFD_IOC</c>.</summary>
        public const int VFD_IOC = 13;

        /// <summary>Driver class value for <c>H5_VFD_ONION</c>.</summary>
        public const int VFD_ONION = 14;

        /// <summary>Driver class value for <c>H5_VFD_RESERVED</c>.</summary>
        public const int VFD_RESERVED = 256;

        /// <summary>Driver class value for <c>H5_VFD_MAX</c>.</summary>
        public const int VFD_MAX = 65535;

        /// <summary>HDF5-owned SEC2 driver identifier.</summary>
        public static long SEC2 => H5DLLImporter.Instance.GetCurrentHid("H5FD_SEC2_id_g");

        /// <summary>HDF5-owned CORE driver identifier.</summary>
        public static long CORE => H5DLLImporter.Instance.GetCurrentHid("H5FD_CORE_id_g");

        /// <summary>HDF5-owned STDIO driver identifier.</summary>
        public static long STDIO => H5DLLImporter.Instance.GetCurrentHid("H5FD_STDIO_id_g");

        /// <summary>HDF5-owned LOG driver identifier.</summary>
        public static long LOG => H5DLLImporter.Instance.GetCurrentHid("H5FD_LOG_id_g");

        /// <summary>HDF5-owned FAMILY driver identifier.</summary>
        public static long FAMILY => H5DLLImporter.Instance.GetCurrentHid("H5FD_FAMILY_id_g");

        /// <summary>HDF5-owned MULTI driver identifier.</summary>
        public static long MULTI => H5DLLImporter.Instance.GetCurrentHid("H5FD_MULTI_id_g");

        /// <summary>HDF5-owned SPLITTER driver identifier.</summary>
        public static long SPLITTER => H5DLLImporter.Instance.GetCurrentHid("H5FD_SPLITTER_id_g");

        /// <summary>HDF5-owned ONION driver identifier.</summary>
        public static long ONION => H5DLLImporter.Instance.GetCurrentHid("H5FD_ONION_id_g");

        /// <summary>Queries virtual-file-driver capability flags, widening native unsigned long output on Windows.</summary>
        public static int driver_query(long driver, out ulong flags)
        {
            // Zero padding before a four-byte Windows write into the portable eight-byte result.
            ulong value = 0;
            var result = driver_query_native(driver, (IntPtr)(&value));
            flags = result >= 0 ? value : 0;

            return result;
        }

        /// <summary>Imports native driver flags using caller-owned unsigned-long storage.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5FDdriver_query"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int driver_query_native(long driver, IntPtr flags);

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5FD()
        {
            H5.open();
        }

        /// <summary>
        /// Define enum for the source of file image callbacks
        /// </summary>
        public enum file_image_op_t
        {
            /// <summary>
            /// Indicates that no file-image operation is specified.
            /// </summary>
            NO_OP,

            /// <summary>
            /// Identifies a file-image buffer operation caused by setting a property list.
            /// </summary>
            PROPERTY_LIST_SET,

            /// <summary>
            /// Identifies a file-image buffer operation caused by copying a property list.
            /// </summary>
            PROPERTY_LIST_COPY,

            /// <summary>
            /// Identifies a file-image buffer operation caused by retrieving a property list.
            /// </summary>
            PROPERTY_LIST_GET,

            /// <summary>
            /// Identifies a file-image buffer operation caused by closing a property list.
            /// </summary>
            PROPERTY_LIST_CLOSE,

            /// <summary>
            /// Identifies a file-image buffer operation caused by opening a file.
            /// </summary>
            FILE_OPEN,

            /// <summary>
            /// Identifies a file-image buffer operation caused by resizing a file.
            /// </summary>
            FILE_RESIZE,

            /// <summary>
            /// Identifies a file-image buffer operation caused by closing a file.
            /// </summary>
            FILE_CLOSE
        }

        /// <summary>
        /// Allocates a file-image buffer on behalf of the native library.
        /// </summary>
        /// <param name="size">The buffer or value size in bytes.</param>
        /// <param name="file_image_op">The file-image operation that caused the native library to invoke this callback.</param>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>The resulting native memory address, or zero if allocation fails.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr image_malloc_t
        (size_t size, file_image_op_t file_image_op, IntPtr udata);

        /// <summary>
        /// Copies file-image data between caller-managed buffers.
        /// </summary>
        /// <param name="dest">The address of the destination buffer.</param>
        /// <param name="src">The address of the source buffer.</param>
        /// <param name="size">The buffer or value size in bytes.</param>
        /// <param name="file_image_op">The file-image operation that caused the native library to invoke this callback.</param>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>The destination buffer address.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr image_memcpy_t
        (IntPtr dest, IntPtr src, size_t size, file_image_op_t file_image_op,
        IntPtr udata);

        /// <summary>
        /// Resizes a file-image buffer on behalf of the native library.
        /// </summary>
        /// <param name="ptr">The address of the memory block to resize or release.</param>
        /// <param name="size">The buffer or value size in bytes.</param>
        /// <param name="file_image_op">The file-image operation that caused the native library to invoke this callback.</param>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>The resulting native memory address, or zero if allocation fails.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr image_realloc_t
        (IntPtr ptr, size_t size, file_image_op_t file_image_op, IntPtr udata);

        /// <summary>
        /// Releases a buffer previously allocated for a file image.
        /// </summary>
        /// <param name="ptr">The address of the memory block to resize or release.</param>
        /// <param name="file_image_op">The file-image operation that caused the native library to invoke this callback.</param>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t image_free_t
        (IntPtr ptr, file_image_op_t file_image_op, IntPtr udata);

        /// <summary>
        /// Copies the user-data context associated with file-image callbacks.
        /// </summary>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>The resulting native memory address, or zero if allocation fails.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr udata_copy_t(IntPtr udata);

        /// <summary>
        /// Releases the user-data context associated with file-image callbacks.
        /// </summary>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t udata_free_t(IntPtr udata);

        /// <summary>
        /// Define structure to hold file image callbacks
        /// </summary>
        public struct file_image_callbacks_t
        {
            /// <summary>
            /// The callback used to allocate file-image buffers.
            /// </summary>
            public image_malloc_t? image_malloc;

            /// <summary>
            /// The callback used to copy file-image buffers.
            /// </summary>
            public image_memcpy_t? image_memcpy;

            /// <summary>
            /// The callback used to resize file-image buffers.
            /// </summary>
            public image_realloc_t? image_realloc;

            /// <summary>
            /// The callback used to release file-image buffers.
            /// </summary>
            public image_free_t? image_free;

            /// <summary>
            /// The callback used to copy the user-data context.
            /// </summary>
            public udata_copy_t? udata_copy;

            /// <summary>
            /// The callback used to release the user-data context.
            /// </summary>
            public udata_free_t? udata_free;

            /// <summary>
            /// The opaque user-data pointer passed to the file-image callbacks.
            /// </summary>
            public IntPtr udata;
        }

        /// <summary>
        /// Matches the native <c>H5FD_file_image_callbacks_t</c> layout using blittable function pointers.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeCallbacks
        {
            /// <summary>
            /// Points to the callback used to allocate file-image buffers.
            /// </summary>
            internal IntPtr image_malloc;

            /// <summary>
            /// Points to the callback used to copy file-image buffers.
            /// </summary>
            internal IntPtr image_memcpy;

            /// <summary>
            /// Points to the callback used to resize file-image buffers.
            /// </summary>
            internal IntPtr image_realloc;

            /// <summary>
            /// Points to the callback used to release file-image buffers.
            /// </summary>
            internal IntPtr image_free;

            /// <summary>
            /// Points to the callback used to copy the user-data context.
            /// </summary>
            internal IntPtr udata_copy;

            /// <summary>
            /// Points to the callback used to release the user-data context.
            /// </summary>
            internal IntPtr udata_free;

            /// <summary>
            /// Holds the opaque user-data pointer passed to the file-image callbacks.
            /// </summary>
            internal IntPtr udata;
        }
    }
}
