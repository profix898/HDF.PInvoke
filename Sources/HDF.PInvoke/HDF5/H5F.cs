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
using System.Text;
using haddr_t = System.UInt64;
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using hssize_t = System.Int64;
using htri_t = System.Int32;
using size_t = System.IntPtr;
using ssize_t = System.IntPtr;
using uint32_t = System.UInt32;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 file operations and file-access constants.
    /// </summary>
    public unsafe sealed partial class H5F
    {
        /// <summary>Creates a stateless H5F instance for compatibility. Call the API directly through <see cref="H5F"/>.</summary>
        public H5F() { }

        /// <summary>Resets the file access property list page buffer size to its native default.</summary>
        public static IntPtr PAGE_BUFFER_SIZE_DEFAULT => new IntPtr(-1);

        /// <summary>Relax checks on unused numeric datatype bits.</summary>
        public const ulong RFIC_UNUSUAL_NUM_UNUSED_NUMERIC_BITS = 1;

        /// <summary>All supported relaxed file integrity checks.</summary>
        public const ulong RFIC_ALL = RFIC_UNUSUAL_NUM_UNUSED_NUMERIC_BITS;

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5F()
        {
            H5.open();
        }

        // Flags for H5F.open() and H5F.create() calls

        /// <summary>
        /// absence of rdwr => rd-only
        /// </summary>
        public const uint ACC_RDONLY = 0x0000u;

        /// <summary>
        /// open for read and write
        /// </summary>
        public const uint ACC_RDWR = 0x0001u;

        /// <summary>
        /// overwrite existing files
        /// </summary>
        public const uint ACC_TRUNC = 0x0002u;

        /// <summary>
        /// fail if file already exists
        /// </summary>
        public const uint ACC_EXCL = 0x0004u;

        /// <summary>
        /// create non-existing files
        /// </summary>
        public const uint ACC_CREAT = 0x0010u;

        /// <summary>
        /// indicate that this file is open for writing in a
        /// single-writer/multi-reader (SWMR) scenario.  Note that the
        /// process(es) opening the file for reading must open the file
        /// with <code>RDONLY</code> access, and use the special
        /// <code>SWMR_READ</code> access flag.
        /// </summary>
        public const uint ACC_SWMR_WRITE = 0x0020u;

        /// <summary>
        /// indicate that this file is open for reading in a
        /// single-writer/multi-reader (SWMR) scenario. Note that the
        /// process(es) opening the file for SWMR reading must also
        /// open the file with the <code>RDONLY</code> flag.
        /// </summary>
        public const uint ACC_SWMR_READ = 0x0040u;

        /// <summary>
        /// Value passed to H5P.set_elink_acc_flags to cause flags to be taken
        /// from the parent file.
        /// </summary>
        public const uint ACC_DEFAULT = 0xffffu;

        // Flags for H5F.get_obj_count() & H5F.get_obj_ids() calls

        /// <summary>
        /// File objects
        /// </summary>
        public const uint OBJ_FILE = 0x0001u;

        /// <summary>
        /// Dataset objects
        /// </summary>
        public const uint OBJ_DATASET = 0x0002u;

        /// <summary>
        /// Group objects
        /// </summary>
        public const uint OBJ_GROUP = 0x0004u;

        /// <summary>
        /// Named datatype objects
        /// </summary>
        public const uint OBJ_DATATYPE = 0x0008u;

        /// <summary>
        /// Attribute objects
        /// </summary>
        public const uint OBJ_ATTR = 0x0010u;

        /// <summary>
        /// All objects:
        /// H5F_OBJ_FILE|H5F_OBJ_DATASET|H5F_OBJ_GROUP|H5F_OBJ_DATATYPE|H5F_OBJ_ATTR)
        /// </summary>
        public const uint OBJ_ALL = 0x001Fu;

        /// <summary>
        /// All local objects:
        /// Restrict search to objects opened through current file ID
        /// (as opposed to objects opened through any file ID accessing this
        /// file)
        /// </summary>
        public const uint OBJ_LOCAL = 0x0020u;

        /// <summary>
        /// Requests the family driver&apos;s default member-file size.
        /// </summary>
        public const hsize_t FAMILY_DEFAULT = 0;

        /// <summary>
        /// The difference between a single file and a set of mounted files
        /// </summary>
        public enum scope_t
        {
            /// <summary>
            /// specified file handle only [value = 0].
            /// </summary>
            LOCAL = 0,

            /// <summary>
            /// entire virtual file [value = 1].
            /// </summary>
            GLOBAL = 1
        }

        /// <summary>
        /// Unlimited file size for H5P.set_external()
        /// </summary>
        public const hsize_t H5F_UNLIMITED = unchecked((hsize_t)(-1));

        /// <summary>
        /// Flags that control the behavior of H5F.close()
        /// </summary>
        public enum close_degree_t
        {
            /// <summary>
            /// Use the degree pre-defined by underlining VFL [value = 0].
            /// </summary>
            DEFAULT = 0,

            /// <summary>
            /// file closes only after all opened objects are closed [value = 1].
            /// </summary>
            WEAK = 1,

            /// <summary>
            /// if no opened objects, file is close; otherwise, file close
            /// fails [value = 2].
            /// </summary>
            SEMI = 2,

            /// <summary>
            /// if there are opened objects, close them first, then close file
            /// [value = 3].
            /// </summary>
            STRONG = 3
        }

        /// <summary>
        /// Current "global" information about a file
        /// (just size info currently)
        /// </summary>
        public struct info_t
        {
            /// <summary>
            /// Version and size information for the file superblock.
            /// </summary>
            public super_t super;

            /// <summary>
            /// Version and size information for the file&apos;s free-space manager.
            /// </summary>
            public free_t free;

            /// <summary>
            /// Version and storage information for shared object-header messages.
            /// </summary>
            public sohm_t sohm;

            /// <summary>
            /// Describes the file superblock and its extension storage.
            /// </summary>
            public struct super_t
            {
                /// <summary>
                /// Superblock version #
                /// </summary>
                public uint version;

                /// <summary>
                /// Superblock size
                /// </summary>
                public hsize_t super_size;

                /// <summary>
                /// Superblock extension size
                /// </summary>
                public hsize_t super_ext_size;
            }

            /// <summary>
            /// Describes the file&apos;s free-space manager and tracked free space.
            /// </summary>
            public struct free_t
            {
                /// <summary>
                /// Version # of file free space management
                /// </summary>
                public uint version;

                /// <summary>
                /// Free space manager metadata size
                /// </summary>
                public hsize_t meta_size;

                /// <summary>
                /// Amount of free space in the file
                /// </summary>
                public hsize_t tot_space;
            }

            /// <summary>
            /// Describes storage used by shared object-header messages.
            /// </summary>
            public struct sohm_t
            {
                /// <summary>
                /// Version # of shared object header info
                /// </summary>
                public uint version;

                /// <summary>
                /// Shared object header message header size
                /// </summary>
                public hsize_t hdr_size;

                /// <summary>
                /// Shared object header message index &amp; heap size
                /// </summary>
                public H5.ih_info_t msgs_info;
            }
        }

        /// <summary>
        ///  Types of allocation requests
        /// </summary>
        public enum mem_t
        {
            /// <summary>
            /// Data should not appear in the free list. [value = -1].
            /// </summary>
            NOLIST = -1,

            /// <summary>
            /// Value not yet set.  Can also be the datatype set in a larger
            /// allocation that will be suballocated by the library.
            /// Must be zero. [value = 0].
            /// </summary>
            DEFAULT = 0,

            /// <summary>
            /// Superblock data [value = 1].
            /// </summary>
            SUPER = 1,

            /// <summary>
            /// B-tree data [value = 2].
            /// </summary>
            BTREE = 2,

            /// <summary>
            /// Raw data (content of datasets, etc.) [value = 3].
            /// </summary>
            DRAW = 3,

            /// <summary>
            /// Global heap data [value = 4].
            /// </summary>
            GHEAP = 4,

            /// <summary>
            /// Local heap data [value = 5].
            /// </summary>
            LHEAP = 5,

            /// <summary>
            /// Object header data [value = 6].
            /// </summary>
            OHDR = 6,

            /// <summary>
            /// Sentinel value [value = 7].
            /// </summary>
            NTYPES
        }

        /// <summary>
        /// Free space section information
        /// </summary>
        public struct sect_info_t
        {
            /// <summary>
            /// Address of free space section
            /// </summary>
            public haddr_t addr;

            /// <summary>
            /// Size of free space section
            /// </summary>
            public hsize_t size;
        }

        /// <summary>
        /// Library's file format versions
        /// </summary>
        public enum libver_t
        {
            /// <summary>
            /// Indicates an invalid file-format version bound.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Use the earliest possible format for storing objects
            /// </summary>
            EARLIEST = 0,

            /// <summary>
            /// Use the latest v18 format for storing objects
            /// </summary>
            V18 = 1,

            /// <summary>
            /// Use the latest v110 format for storing objects
            /// </summary>
            V110 = 2,

            /// <summary>
            /// Use the latest possible format for storing objects
            /// </summary>
            V112 = 3,

            /// <summary>
            /// Use the 1.14 file format for storing objects.
            /// </summary>
            V114 = 4,

            /// <summary>
            /// Use the 2.0 file format for storing objects.
            /// </summary>
            V200 = 5,

            /// <summary>
            /// Use the latest file format for storing objects.
            /// </summary>
            LATEST = V200,

            /// <summary>
            /// Sentinel.
            /// </summary>
            NBOUNDS
        }

        /// <summary>
        /// File space handling strategy
        /// </summary>
        public enum fspace_strategy_t
        {
            /// <summary>
            /// Mechanisms: free-space managers, aggregators, and virtual
            /// file drivers. This is the library default when not set.
            /// </summary>
            FSM_AGGR = 0,

            /// <summary>
            /// Mechanisms: free-space managers with embedded paged
            /// aggregation and virtual file drivers
            /// </summary>
            PAGE = 1,

            /// <summary>
            /// Mechanisms: aggregators and virtual file drivers
            /// </summary>
            AGGR = 2,

            /// <summary>
            /// Mechanisms: virtual file drivers
            /// </summary>
            NONE = 3,

            /// <summary>
            /// Alias of <see cref="NONE"/> that does not match the native name.
            /// </summary>
            [Obsolete("Use NONE.")]
            AGGR_NONE = NONE,

            /// <summary>
            /// Sentinel.
            /// </summary>
            NTYPES
        }

        /// <summary>
        /// Deprecated: File space handling strategy for release 1.10.0
        /// They are mapped to H5F_fspace_strategy_t as defined above from
        /// release 1.10.1 onwards
        /// </summary>
        public enum file_space_type_t
        {
            /// <summary>
            /// Default (or current) free space strategy setting
            /// </summary>
            DEFAULT = 0,

            /// <summary>
            /// Persistent free space managers, aggregators, virtual file
            /// driver
            /// </summary>
            ALL_PERSIST = 1,

            /// <summary>
            /// Non-persistent free space managers, aggregators, virtual file
            /// driver. This is the library default
            /// </summary>
            ALL = 2,

            /// <summary>
            /// Aggregators, Virtual file driver
            /// </summary>
            AGGR_VFD = 3,

            /// <summary>
            /// Virtual file driver
            /// </summary>
            VFD = 4,

            /// <summary>
            /// The number of legacy file-space strategies; this sentinel is not a usable strategy.
            /// </summary>
            NTYPES
        }

        /// <summary>
        /// The number of metadata read categories represented by retry_info_t.
        /// </summary>
        public const int NUM_METADATA_READ_RETRY_TYPES = 21;

        /// <summary>
        /// Data structure to report the collection of read retries for
        /// metadata items with checksum. Used by public routine
        /// <code>H5F.get_metadata_read_retry_info</code>
        /// </summary>
        public struct retry_info_t
        {
            /// <summary>
            /// The number of bins in each allocated metadata-read retry histogram.
            /// </summary>
            public uint nbins;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 0; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries0;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 1; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries1;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 2; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries2;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 3; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries3;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 4; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries4;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 5; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries5;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 6; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries6;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 7; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries7;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 8; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries8;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 9; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries9;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 10; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries10;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 11; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries11;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 12; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries12;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 13; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries13;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 14; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries14;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 15; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries15;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 16; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries16;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 17; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries17;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 18; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries18;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 19; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries19;

            /// <summary>
            /// Pointer to the native retry-count histogram for metadata-read category 20; zero indicates that no histogram is allocated.
            /// </summary>
            public IntPtr retries20;
        }

        /// <summary>
        /// Callback for <code>H5P.set_object_flush_cb</code> in a file access
        /// property list
        /// </summary>
        /// <param name="object_id">The identifier of the file or object to flush.</param>
        /// <param name="udata">The opaque caller-provided callback context.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t flush_cb_t(hid_t object_id, IntPtr udata);

        /// <summary>
        /// Clears the external link open file cache.
        /// https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gafcc153d8606829d4401e93305e5246d7
        /// </summary>
        /// <param name="file_id">File identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fclear_elink_file_cache"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t clear_elink_file_cache(hid_t file_id);

        /// <summary>
        /// Terminates access to an HDF5 file.
        /// https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gac55cd91d80822e4f8c2a7f04ea71b124
        /// </summary>
        /// <param name="file_id">Identifier of a file to which access is
        /// terminated.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t file_id);

        /// <summary>
        /// Creates an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gae64b51ee9ac0781bc4ccc599d98387f4
        /// </summary>
        /// <param name="filename">Name of the file to access.</param>
        /// <param name="flags">File access flags (H5.ACC_*).</param>
        /// <param name="create_plist">File creation property list identifier.
        /// </param>
        /// <param name="access_plist">File access property list identifier.
        /// </param>
        /// <returns>Returns a file identifier if successful; otherwise returns
        /// a negative value.</returns>
        /// <remarks><paramref name="filename"/> is marshalled as UTF-8.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fcreate", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (string filename, uint flags, hid_t create_plist = H5P.DEFAULT, hid_t access_plist = H5P.DEFAULT);

        /// <summary>
        /// Flushes all buffers associated with a file to disk.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gae686870f0a276c4d06bbc667b2c24124
        /// </summary>
        /// <param name="object_id">Identifier of object used to identify the
        /// file.</param>
        /// <param name="scope">Specifies the scope of the flushing
        /// action.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fflush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t flush(hid_t object_id, scope_t scope);

        /// <summary>
        /// Converts a file&apos;s superblock and related structures to the format supported by H5Fformat_convert.
        /// </summary>
        /// <param name="fid">The fid value passed to the native function.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fformat_convert"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t format_convert_super(hid_t fid);

        /// <summary>
        /// Returns a file access property list identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga359585c49f82f5199178777b39e780f4
        /// </summary>
        /// <param name="file_id">Identifier of file of which to get access
        /// property list</param>
        /// <returns>Returns a file access property list identifier if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_access_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_access_plist(hid_t file_id);

        /// <summary>
        /// Returns a file creation property list identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga2f823a9e929b00b06a6be80619a61778
        /// </summary>
        /// <param name="file_id">Identifier of file of which to get creation
        /// property list</param>
        /// <returns>Returns a file access property list identifier if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_create_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_create_plist(hid_t file_id);

        /// <summary>
        /// Retrieves the setting for whether or not a file will create minimized dataset object headers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gae688a27695349925f08eaa3c44f99265
        /// </summary>
        /// <param name="file_id">File identifier</param>
        /// <param name="minimize">Flag indicating whether the library will or will not
        /// create minimized dataset object headers</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_dset_no_attrs_hint"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_dset_no_attrs_hint(hid_t file_id, ref hbool_t minimize);

        /// <summary>
        /// Retrieves a copy of the image of an existing, open file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gadc53f4e76b1199cb5d2a8cb7fbb114ad
        /// </summary>
        /// <param name="file_id">Target file identifier</param>
        /// <param name="buf_ptr">Pointer to the buffer into which the image of
        /// the HDF5 file is to be copied</param>
        /// <param name="buf_len">Size of the supplied buffer</param>
        /// <returns>If successful, returns the size in bytes of the buffer
        /// required to store the file image if successful; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_file_image"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial ssize_t get_file_image
            (hid_t file_id, IntPtr buf_ptr, IntPtr buf_len);

        /// <summary>
        /// Returns the size of an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga515426821321c261a825b4e4a3f576fe
        /// </summary>
        /// <param name="file_id">Identifier of a currently-open HDF5
        /// file</param>
        /// <param name="size">Size of the file, in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_filesize"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_filesize
            (hid_t file_id, ref hsize_t size);

        /// <summary>
        /// Retrieves free-space section information for a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of a currently-open HDF5
        /// file</param>
        /// <param name="type">The file memory allocation type.</param>
        /// <param name="nsects">The number of free-space sections.</param>
        /// <param name="sect_info">Array of instances of
        /// <code>H5F.sect_info_t</code> in which the free-space section
        /// information is to be returned.</param>
        /// <returns>The total number of free-space sections, or a negative value on failure.</returns>
        public static ssize_t get_free_sections(hid_t file_id, mem_t type, size_t nsects, sect_info_t[]? sect_info)
        {
            if (nsects.ToInt64() < 0 || sect_info != null && nsects.ToInt64() > sect_info.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(nsects));
            }

            return get_free_sections_array_native(file_id, type, nsects, sect_info);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_free_sections"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial ssize_t get_free_sections_array_native(hid_t file_id, mem_t type, size_t nsects, sect_info_t[]? sect_info);

        /// <summary>
        /// Returns the amount of free space in a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga3ef2673183567543346668a8f1eca2e9
        /// </summary>
        /// <param name="file_id">Identifier of a currently-open HDF5
        /// file</param>
        /// <returns>Returns the amount of free space in the file if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_freespace"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hssize_t get_freespace(hid_t file_id);

        /// <summary>
        /// Returns global information for a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gaced8c09c1559636a9c3f33dff3f4520e
        /// </summary>
        /// <param name="obj_id">Object identifier for any object in the
        /// file.</param>
        /// <param name="bh_info">Struct containing global file
        /// information.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_info2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info
            (hid_t obj_id, ref H5F.info_t bh_info);

        /// <summary>
        /// Determines the read/write or read-only status of a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga466179d7783d256329c2e3110055a16c
        /// </summary>
        /// <param name="file_id">File identifier for a currently-open HDF5
        /// file.</param>
        /// <param name="intent">Intended access mode flag as originally passed
        /// with H5Fopen.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_intent"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_intent(hid_t file_id, ref uint intent);

        /// <summary>
        /// Obtain current metadata cache configuration for target file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of the target file</param>
        /// <param name="config_ptr">Pointer to the instance of
        /// <code>H5AC_cache_config_t</code> in which the current metadata
        /// cache configuration is to be reported.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_mdc_config"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_config
            (hid_t file_id, ref H5AC.cache_config_t config_ptr);

        /// <summary>
        /// Obtain target file's metadata cache hit rate.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of the target file</param>
        /// <param name="hit_rate_ptr">Pointer to the double in which the hit
        /// rate is returned.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_mdc_hit_rate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_hit_rate
            (hid_t file_id, ref double hit_rate_ptr);

        /// <summary>
        /// Obtain information about a cache image if it exists.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of the target file.</param>
        /// <param name="image_addr">Offset of the cache image if it exists,
        /// or <code>HADDR_UNDEF</code> if it does not.</param>
        /// <param name="image_len">Length of the cache image if it exists,
        /// or 0 if it does not.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_mdc_image_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_image_info
            (hid_t file_id, ref haddr_t image_addr, ref haddr_t image_len);

        /// <summary>
        /// Gets the current metadata cache logging status.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of an open HDF5 file.</param>
        /// <param name="is_enabled">Whether logging is enabled.</param>
        /// <param name="is_currently_logging">Whether events are currently
        /// being logged.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_mdc_logging_status"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_logging_status
            (hid_t file_id, ref hbool_t is_enabled, ref hbool_t is_currently_logging);

        /// <summary>
        /// Obtain current metadata cache size data for specified file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of the target file</param>
        /// <param name="max_size_ptr">Pointer to the location in which the
        /// current cache maximum size is to be returned, or NULL if this datum
        /// is not desired.</param>
        /// <param name="min_clean_size_ptr">Pointer to the location in which
        /// the current cache minimum clean size is to be returned, or NULL if
        /// that datum is not desired.</param>
        /// <param name="cur_size_ptr">Pointer to the location in which the
        /// current cache size is to be returned, or NULL if that datum is not
        /// desired.</param>
        /// <param name="cur_num_entries_ptr">Pointer to the location in which
        /// the current number of entries in the cache is to be returned, or
        /// NULL if that datum is not desired.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_mdc_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_size
            (hid_t file_id, ref size_t max_size_ptr, ref size_t min_clean_size_ptr, ref size_t cur_size_ptr, ref int cur_num_entries_ptr);

        /// <summary>
        /// Retrieves the collection of read retries for metadata entries with
        /// checksum.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier for a currently opened HDF5 file.</param>
        /// <param name="info">Struct containing the collection of read retries
        /// for metadata entries with checksum.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Release each non-null retry-bin pointer in the returned structure with H5.free_memory.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_metadata_read_retry_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_metadata_read_retry_info
            (hid_t file_id, ref retry_info_t info);

        /// <summary>
        /// Retrieves name of file to which object belongs.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="obj_id">Identifier of the object for which the
        /// associated filename is sought.</param>
        /// <param name="name">Buffer to contain the returned filename.</param>
        /// <param name="size">Buffer size, in bytes.</param>
        /// <returns>Returns the length of the filename if successful; otherwise
        /// returns a negative value.</returns>
        public static ssize_t get_name(hid_t obj_id, StringBuilder? name, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_name_utf8(obj_id, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Fget_name</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_name_utf8(hid_t obj_id, byte* buffer, size_t size);

        /// <summary>
        /// Returns the number of open object identifiers for an open file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gadcdae0aca7c88064db0d32de7f1e31f2
        /// </summary>
        /// <param name="file_id">Identifier of a currently-open HDF5 file.
        /// </param>
        /// <param name="types">Type of object for which identifiers are to be
        /// returned.</param>
        /// <returns>Returns the number of open objects if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_obj_count"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial ssize_t get_obj_count
            (hid_t file_id, uint types);

        /// <summary>
        /// Returns a list of open object identifiers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga35e72579bd07433162b80ddc0bd0c5b1
        /// </summary>
        /// <param name="file_id">Identifier of a currently-open HDF5 file.</param>
        /// <param name="types">Type of object for which identifiers are to be
        /// returned.</param>
        /// <param name="max_objs">Maximum number of object identifiers to be
        /// returned.</param>
        /// <param name="obj_id_list">Pointer to the returned list of open
        /// object identifiers.</param>
        /// <returns>Returns number of objects placed into obj_id_list if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_obj_ids"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial ssize_t get_obj_ids
            (hid_t file_id, uint types, size_t max_objs, IntPtr obj_id_list);

        /// <summary>
        /// Retrieves statistics about page access when it is enabled.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">File identifier</param>
        /// <param name="accesses">Two integer array for the number of metadata
        /// and raw data accesses to the page buffer</param>
        /// <param name="hits">Two integer array for the number of metadata
        /// and raw data hits in the page buffer</param>
        /// <param name="misses">Two integer array for the number of metadata
        /// and raw data misses in the page buffer</param>
        /// <param name="evictions">Two integer array for the number of
        /// metadata and raw data evictions from the page buffer</param>
        /// <param name="bypasses">Two integer array for the number of metadata
        /// and raw data accesses that bypass the page buffer</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentNullException">An output array is null.</exception>
        /// <exception cref="ArgumentException">An output array has fewer than two elements.</exception>
        public static herr_t get_page_buffering_stats(hid_t file_id, uint[] accesses,
            uint[] hits, uint[] misses, uint[] evictions, uint[] bypasses)
        {
            // Native HDF5 writes metadata and raw-data counters into each output.
            ValidatePageCounters(accesses, nameof(accesses));
            ValidatePageCounters(hits, nameof(hits));
            ValidatePageCounters(misses, nameof(misses));
            ValidatePageCounters(evictions, nameof(evictions));
            ValidatePageCounters(bypasses, nameof(bypasses));

            return GetPageBufferingStats(file_id, accesses, hits, misses, evictions, bypasses);
        }

        /// <summary>
        /// Rejects page-counter arrays that cannot hold both metadata and raw-data statistics.
        /// </summary>
        private static void ValidatePageCounters(uint[] counters, string name)
        {
            if (counters == null)
            {
                throw new ArgumentNullException(name);
            }

            if (counters.Length < 2)
            {
                throw new ArgumentException("Two counters are required (metadata and raw data).", name);
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Fget_page_buffering_stats</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_page_buffering_stats"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t GetPageBufferingStats(hid_t file_id, uint[] accesses, uint[] hits, uint[] misses, uint[] evictions, uint[] bypasses);

        /// <summary>
        /// Returns pointer to the file handle from the virtual file driver.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gae4020a66fb8da0586e3b74c81ffccea4
        /// </summary>
        /// <param name="file_id">Identifier of the file to be queried.</param>
        /// <param name="fapl">File access property list identifier.</param>
        /// <param name="file_handle">Pointer to the file handle being used by
        /// the low-level virtual file driver.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fget_vfd_handle"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_vfd_handle
            (hid_t file_id, hid_t fapl, ref IntPtr file_handle);

        /// <summary>
        /// Determines whether a file is in the HDF5 format.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga6055c2ea3438bd4aaf221eba66843225
        /// </summary>
        /// <returns>When successful, returns a positive value, for TRUE,
        /// or 0 (zero), for FALSE. On any error, including the case that
        /// the file does not exist, returns a negative value.</returns>
        /// <remarks><paramref name="filename"/> is marshalled as UTF-8.</remarks>
        /// <param name="filename">The filesystem path, marshalled as UTF-8 for managed string overloads.</param>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fis_hdf5", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t is_hdf5(string filename);

        /// <summary>
        /// Mounts a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga9f5ca4c8695597e83568f9f4717fc083
        /// </summary>
        /// <param name="loc">Identifier for of file or group in which name
        /// is defined.</param>
        /// <param name="name">Name of the group onto which the file specified
        /// by <paramref name="child"/> is to be mounted.</param>
        /// <param name="child">Identifier of the file to be mounted.</param>
        /// <param name="plist">File mount property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fmount"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t mount
            (hid_t loc, byte[] name, hid_t child, hid_t plist = H5P.DEFAULT);

        /// <summary>
        /// Mounts a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga9f5ca4c8695597e83568f9f4717fc083
        /// </summary>
        /// <param name="loc">Identifier for of file or group in which name
        /// is defined.</param>
        /// <param name="name">Name of the group onto which the file specified
        /// by <paramref name="child"/> is to be mounted.</param>
        /// <param name="child">Identifier of the file to be mounted.</param>
        /// <param name="plist">File mount property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fmount", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t mount
            (hid_t loc, string name, hid_t child, hid_t plist = H5P.DEFAULT);

        /// <summary>
        /// Opens an existing HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#gaa3f4f877b9bb591f3880423ed2bf44bc
        /// </summary>
        /// <param name="filename">Name of the file to be opened.</param>
        /// <param name="flags">File access flags. (<code>H5F_ACC_RDWR</code>
        /// or <code>H5F_ACC_RDONLY</code>)</param>
        /// <param name="plist">Identifier for the file access properties
        /// list.</param>
        /// <returns>Returns a file identifier if successful; otherwise returns
        /// a negative value.</returns>
        /// <remarks><paramref name="filename"/> is marshalled as UTF-8.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fopen", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (string filename, uint flags, hid_t plist = H5P.DEFAULT);

        /// <summary>
        /// Returns a new identifier for a previously-opened HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga3f213eb05c5419d63ba168c30036e47b
        /// </summary>
        /// <param name="file_id">Identifier of a file for which an additional
        /// identifier is required.</param>
        /// <returns>Returns a new file identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Freopen"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t reopen(hid_t file_id);

        /// <summary>
        /// Reset hit rate statistics counters for the target file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of the target file.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Freset_mdc_hit_rate_stats"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t reset_mdc_hit_rate_stats(hid_t file_id);

        /// <summary>
        /// Resets the page buffer statistics.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga7ef1c0aab9a7a9112a8d0a788ec8696c
        /// </summary>
        /// <param name="file_id">File identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Freset_page_buffering_stats"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t reset_page_buffering_stats(hid_t file_id);

        /// <summary>
        /// Sets the flag to create minimized dataset object headers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">File identifier</param>
        /// <param name="minimize">Flag indicating whether the library will or will not
        /// create minimized dataset object headers</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_dset_no_attrs_hint(hid_t file_id, hbool_t minimize) =>
            set_dset_no_attrs_hint_native(file_id, minimize == 0 ? (byte)0 : (byte)1);

        /// <summary>Passes the normalized C boolean hint.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fset_dset_no_attrs_hint"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_dset_no_attrs_hint_native(hid_t file_id, hbool_t minimize);

        /// <summary>
        /// Attempt to configure metadata cache of target file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of the target file</param>
        /// <param name="config_ptr">Pointer to the instance of
        /// <code>H5AC_cache_config_t</code> containing the desired
        /// configuration.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_mdc_config(hid_t file_id, ref H5AC.cache_config_t config_ptr)
        {
            var config = config_ptr;
            config.NormalizeBooleans();

            return set_mdc_config_native(file_id, ref config);
        }

        /// <summary>Passes the normalized configuration to HDF5.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fset_mdc_config"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_mdc_config_native(hid_t file_id, ref H5AC.cache_config_t config_ptr);

        /// <summary>
        /// Starts logging metadata cache events if logging was previously
        /// enabled.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of an open HDF5 file.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fstart_mdc_logging"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t start_mdc_logging(hid_t file_id);

        /// <summary>
        /// Enables SWMR writing mode for a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">A file identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fstart_swmr_write"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t start_swmr_write(hid_t file_id);

        /// <summary>
        /// Stops logging metadata cache events if logging was previously
        /// enabled and is currently ongoing.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html
        /// </summary>
        /// <param name="file_id">Identifier of an open HDF5 file.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Fstop_mdc_logging"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t stop_mdc_logging(hid_t file_id);

        /// <summary>
        /// Unmounts a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga79e80cbf6d9782402b353b763162779c
        /// </summary>
        /// <param name="loc">File or group identifier for the location at
        /// which the specified file is to be unmounted.</param>
        /// <param name="name">Name of the mount point.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Funmount"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t unmount(hid_t loc, byte[] name);

        /// <summary>
        /// Unmounts a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_f.html#ga79e80cbf6d9782402b353b763162779c
        /// </summary>
        /// <param name="loc">File or group identifier for the location at
        /// which the specified file is to be unmounted.</param>
        /// <param name="name">Name of the mount point.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Funmount", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t unmount(hid_t loc, string name);
    }
}
