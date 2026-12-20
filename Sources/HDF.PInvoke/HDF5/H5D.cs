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
using htri_t = System.Int32;
using size_t = System.IntPtr;
using ssize_t = System.IntPtr;
using uint32_t = System.UInt32;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 dataset creation, storage, and I/O operations.
    /// </summary>
    public unsafe sealed partial class H5D
    {
        /// <summary>Creates a stateless H5D instance for compatibility. Call the API directly through <see cref="H5D"/>.</summary>
        public H5D() { }

        /// <summary>
        /// Requests the default number of slots in the raw-data chunk cache.
        /// </summary>
        public static readonly size_t CACHE_NSLOTS_DEFAULT = new IntPtr(-1);

        /// <summary>
        /// Requests the default raw-data chunk-cache capacity in bytes.
        /// </summary>
        public static readonly size_t CACHE_NBYTES_DEFAULT = new IntPtr(-1);

        /// <summary>
        /// Requests the default raw-data chunk-cache preemption policy.
        /// </summary>
        public const float CACHE_W0_DEFAULT = -1.0f;

        /// <summary>
        /// Bit flags for the H5Pset_chunk_opts() and H5Pget_chunk_opts()
        /// </summary>
        public const uint DONT_FILTER_PARTIAL_CHUNKS = 0x0002u;

        /// <summary>
        /// The native property name selecting direct chunk writes.
        /// </summary>
        public const string XFER_DIRECT_CHUNK_WRITE_FLAG_NAME =
            "direct_chunk_flag";

        /// <summary>
        /// The native property name holding the direct-write filter mask.
        /// </summary>
        public const string XFER_DIRECT_CHUNK_WRITE_FILTERS_NAME =
            "direct_chunk_filters";

        /// <summary>
        /// The native property name holding direct-write chunk coordinates.
        /// </summary>
        public const string XFER_DIRECT_CHUNK_WRITE_OFFSET_NAME =
            "direct_chunk_offset";

        /// <summary>
        /// The native property name holding the size of direct-write chunk data.
        /// </summary>
        public const string XFER_DIRECT_CHUNK_WRITE_DATASIZE_NAME =
            "direct_chunk_datasize";

        /// <summary>
        /// Values for the H5D_LAYOUT property
        /// </summary>
        public enum layout_t
        {
            /// <summary>
            /// error.
            /// </summary>
            LAYOUT_ERROR = -1,

            /// <summary>
            /// raw data is small (&lt; 64KB).
            /// </summary>
            COMPACT = 0,

            /// <summary>
            /// contiguous layout.
            /// </summary>
            CONTIGUOUS = 1,

            /// <summary>
            /// chunked or tiled layout.
            /// </summary>
            CHUNKED = 2,

            /// <summary>
            /// actual data is stored in other datasets.
            /// </summary>
            VIRTUAL = 3,

            /// <summary>
            /// this one must be last!.
            /// </summary>
            NLAYOUTS
        }

        /// <summary>
        /// Types of chunk index data structures
        /// </summary>
        public enum chunk_index_t
        {
            /// <summary>
            /// v1 B-tree index [value = 0]
            /// </summary>
            BTREE = 0,

            /// <summary>
            /// Single Chunk index (cur dims[]=max dims[]=chunk dims[];
            /// filtered &amp; non-filtered)
            /// </summary>
            SINGLE = 1,

            /// <summary>
            /// Implicit: No Index (H5D_ALLOC_TIME_EARLY, non-filtered,
            /// fixed dims)
            /// </summary>
            NONE = 2,

            /// <summary>
            /// Fixed array (for 0 unlimited dims)
            /// </summary>
            FARRAY = 3,

            /// <summary>
            /// Extensible array (for 1 unlimited dim)
            /// </summary>
            EARRAY = 4,

            /// <summary>
            /// v2 B-tree index (for >1 unlimited dims)
            /// </summary>
            BT2 = 5,

            /// <summary>
            /// The number of chunk-index types; this sentinel is not a usable index type.
            /// </summary>
            IDX_NTYPES
        }

        /// <summary>
        /// Values for the space allocation time property
        /// </summary>
        public enum alloc_time_t
        {
            /// <summary>
            /// Error.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Default (layout dependent).
            /// </summary>
            DEFAULT = 0,

            /// <summary>
            /// Allocate on creation.
            /// </summary>
            EARLY = 1,

            /// <summary>
            /// Allocate on first write.
            /// </summary>
            LATE = 2,

            /// <summary>
            /// Allocate incrementally (by chunk).
            /// </summary>
            INCR = 3
        }

        /// <summary>
        /// Values for the status of space allocation
        /// </summary>
        public enum space_status_t
        {
            /// <summary>
            /// Error.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Space has not been allocated for this dataset.
            /// </summary>
            NOT_ALLOCATED = 0,

            /// <summary>
            /// Space has been partially allocated for this dataset. (Used only for datasets with chunked storage.).
            /// </summary>
            PART_ALLOCATED = 1,

            /// <summary>
            /// Space has been allocated for this dataset.
            /// </summary>
            ALLOCATED = 2
        }

        /// <summary>
        /// Values for time of writing fill value property
        /// </summary>
        public enum fill_time_t
        {
            /// <summary>
            /// Error.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Fill on allocation.
            /// </summary>
            ALLOC = 0,

            /// <summary>
            /// Never write fill values.
            /// </summary>
            NEVER = 1,

            /// <summary>
            /// Fill if fill-value was set.
            /// </summary>
            IFSET = 2
        }

        /// <summary>
        /// Values for fill value status
        /// </summary>
        public enum fill_value_t
        {
            /// <summary>
            /// Error.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// No fill value defined.
            /// </summary>
            UNDEFINED = 0,

            /// <summary>
            /// Default fill-value.
            /// </summary>
            DEFAULT = 1,

            /// <summary>
            /// User-defined fill-value.
            /// </summary>
            USER_DEFINED = 2
        }

        /// <summary>
        /// Values for VDS bounds option
        /// </summary>
        public enum vds_view_t
        {
            /// <summary>
            /// Indicates an invalid virtual-dataset view.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Ends the virtual extent at the first missing source mapping.
            /// </summary>
            FIRST_MISSING = 0,

            /// <summary>
            /// Includes mappings through the last available source, using fill values for missing sources.
            /// </summary>
            LAST_AVAILABLE = 1
        }

        /// <summary>
        /// Callback for <code>H5P.set_append_flush</code> in a dataset access
        /// property list
        /// </summary>
        /// <param name="dataset_id">The dataset identifier.</param>
        /// <param name="cur_dims">Pointer to the current dataset dimensions (unsigned 64-bit values), one per dataset dimension. Read only during the callback.</param>
        /// <param name="op_data">The caller-provided callback state.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t append_cb_t
        (hid_t dataset_id, IntPtr cur_dims, IntPtr op_data);

        /// <summary>
        /// Delegate for H5Dgather() callback
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="dst_buf">Pointer to the destination buffer which has
        /// been filled with the next set of elements gathered.</param>
        /// <param name="dst_buf_bytes_used">Pointer to the number of valid
        /// bytes in <paramref name="dst_buf"/>.</param>
        /// <param name="op_data">User-defined pointer to data required by the
        /// callback function.</param>
        /// <returns>The callback function should return zero (0) to indicate
        /// success, and a negative value to indicate failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t gather_func_t
        (
        IntPtr dst_buf,
        size_t dst_buf_bytes_used,
        IntPtr op_data
        );

        /// <summary>
        /// Delegate for H5Diterate() callback
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="elem">Pointer to the memory buffer containing the
        /// current data element</param>
        /// <param name="type_id">Datatype identifier for the elements stored
        /// in <paramref name="elem"/></param>
        /// <param name="ndim">Number of dimensions for the
        /// <paramref name="point"/> array</param>
        /// <param name="point">Array containing the location of the element
        /// within the original dataspace</param>
        /// <param name="op_data">Pointer to any user-defined data associated
        /// with the operation</param>
        /// <returns>Zero causes the iterator to continue, returning zero when
        /// all data elements have been processed. A positive value causes the
        /// iterator to immediately return that positive value, indicating
        /// short-circuit success. A negative value causes the iterator to
        /// immediately return that value, indicating failure.</returns>
        public delegate herr_t operator_t
        (
        IntPtr elem,
        hid_t type_id,
        uint ndim,
        hsize_t[] point,
        IntPtr op_data
        );

        /// <summary>
        /// Delegate for H5Dscatter()
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="src_buf">Pointer to the buffer holding the next set of
        /// elements to scatter. </param>
        /// <param name="src_buf_bytes_used">Pointer to the number of valid
        /// bytes in <paramref name="src_buf"/>.</param>
        /// <param name="op_data">User-defined pointer to data required by the
        /// callback function.</param>
        /// <returns>The callback function should return zero (0) to indicate
        /// success, and a negative value to indicate failure.</returns>
        public delegate herr_t scatter_func_t
        (
        ref IntPtr src_buf/*out*/,
        ref size_t src_buf_bytes_used/*out*/,
        IntPtr op_data
        );

        /// <summary>
        /// Closes the specified dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gae47c3f38db49db127faf221624c30609
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to close access to.
        /// </param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t dset_id);

        /// <summary>
        /// Creates a new dataset and links it into the file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gabf62045119f4e9c512d87d77f2f992df
        /// </summary>
        /// <param name="loc_id">Location identifier</param>
        /// <param name="name">Dataset name</param>
        /// <param name="type_id">Datatype identifier</param>
        /// <param name="space_id">Dataspace identifier</param>
        /// <param name="lcpl_id">Link creation property list</param>
        /// <param name="dcpl_id">Dataset creation property list</param>
        /// <param name="dapl_id">Dataset access property list</param>
        /// <returns>Returns a dataset identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dcreate2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (hid_t loc_id, byte[] name, hid_t type_id, hid_t space_id, hid_t lcpl_id = H5P.DEFAULT, hid_t dcpl_id = H5P.DEFAULT, hid_t dapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates a new dataset and links it into the file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gabf62045119f4e9c512d87d77f2f992df
        /// </summary>
        /// <param name="loc_id">Location identifier</param>
        /// <param name="name">Dataset name</param>
        /// <param name="type_id">Datatype identifier</param>
        /// <param name="space_id">Dataspace identifier</param>
        /// <param name="lcpl_id">Link creation property list</param>
        /// <param name="dcpl_id">Dataset creation property list</param>
        /// <param name="dapl_id">Dataset access property list</param>
        /// <returns>Returns a dataset identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dcreate2", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (hid_t loc_id, string name, hid_t type_id, hid_t space_id, hid_t lcpl_id = H5P.DEFAULT, hid_t dcpl_id = H5P.DEFAULT, hid_t dapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates a dataset in a file without linking it into the file structure.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga15a77e82383d821fee8ecbf9ab8408cb
        /// </summary>
        /// <param name="file_id">Identifier of the file or group within which
        /// to create the dataset.</param>
        /// <param name="type_id">Identifier of the datatype to use when
        /// creating the dataset.</param>
        /// <param name="space_id">Identifier of the dataspace to use when
        /// creating the dataset.</param>
        /// <param name="dcpl_id">Dataset creation property list identifier.</param>
        /// <param name="dapl_id">Dataset access property list identifier.</param>
        /// <returns>Returns a dataset identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dcreate_anon"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_anon
            (hid_t file_id, hid_t type_id, hid_t space_id, hid_t dcpl_id = H5P.DEFAULT, hid_t dapl_id = H5P.DEFAULT);

        /// <summary>
        /// Fills dataspace elements with a fill value in a memory buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga8d4a57e2b2b8c95cfecf6f75bdaa8343
        /// </summary>
        /// <param name="fill">Pointer to the fill value to be used.</param>
        /// <param name="fill_type">Fill value datatype identifier.</param>
        /// <param name="buf">Pointer to the memory buffer containing the
        /// selection to be filled.</param>
        /// <param name="buf_type">Datatype of dataspace elements to be filled.
        /// </param>
        /// <param name="space">Dataspace describing memory buffer and
        /// containing the selection to be filled.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dfill"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t fill
            (IntPtr fill, hid_t fill_type, IntPtr buf, hid_t buf_type, hid_t space);

        /// <summary>
        /// Flushes all buffers associated with a dataset to disk.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga4a2175a62baa1e35ad2467bb1fdff1f7
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to be flushed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dflush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t flush(hid_t dset_id);

        /// <summary>Converts a chunked dataset to version-one B-tree indexing or downgrades a compact or contiguous layout to version three when necessary.</summary>
        /// <remarks>Virtual datasets are unchanged. HDF5 exposes this operation for its format conversion tools.</remarks>
        /// <param name="dset_id">Identifier of the dataset to convert.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dformat_convert"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t format_convert(hid_t dset_id);

        /// <summary>
        /// Gathers data from a selection within a memory buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="src_space_id">Identifier for the dataspace describing
        /// both the dimensions of the source buffer and the selection within
        /// the source buffer to gather data from.</param>
        /// <param name="src_buf">Source buffer which the data will be gathered
        /// from.</param>
        /// <param name="type_id"> Identifier for the datatype describing the
        /// data in both the source and definition buffers. This is only used
        /// to calculate the element size.</param>
        /// <param name="dst_buf_size">Size in bytes of
        /// <paramref name="dst_buf"/>.</param>
        /// <param name="dst_buf">Destination buffer where the gathered data
        /// will be placed.</param>
        /// <param name="op">Callback function which handles the gathered data.
        /// Optional if <paramref name="dst_buf"/> is large enough to hold all
        /// of the gathered data; required otherwise.</param>
        /// <param name="op_data">User-defined pointer to data required by
        /// <paramref name="op"/>.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>An exception thrown by <paramref name="op"/> stops the operation and is rethrown after the native call returns.</remarks>
        public static herr_t gather
            (hid_t src_space_id, IntPtr src_buf, hid_t type_id, size_t dst_buf_size, IntPtr dst_buf, gather_func_t? op, IntPtr op_data)
        {
            if (op == null)
            {
                return gather_native(src_space_id, src_buf, type_id, dst_buf_size, dst_buf, IntPtr.Zero, op_data);
            }

            return CallbackBridge.Execute(op, op_data, (src_space_id, src_buf, type_id, dst_buf_size, dst_buf), CallbackBridge.GatherAddress,
                static (s, address, context) => gather_native(s.src_space_id, s.src_buf, s.type_id, s.dst_buf_size, s.dst_buf, address, context));
        }

        /// <summary>Invokes the native <c>H5Dgather</c> entry point using its explicit ABI declaration.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dgather"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t gather_native
            (hid_t src_space_id, IntPtr src_buf, hid_t type_id, size_t dst_buf_size, IntPtr dst_buf, IntPtr op, IntPtr op_data);

        /// <summary>
        /// Returns the dataset access property list associated with a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga252c0ddac7a7817bd757190e7398353b
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to get access
        /// property list of.</param>
        /// <returns>Returns a dataset access property list identifier if
        /// Ssuccessful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_access_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_access_plist(hid_t dset_id);

        /// <summary>Gets the index implementation used to locate chunks in a chunked dataset.</summary>
        /// <param name="did">The dataset identifier.</param>
        /// <param name="idx_type">Receives the native chunk-index implementation type.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_chunk_index_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_chunk_index_type
            (hid_t did, ref chunk_index_t idx_type);

        /// <summary>
        /// Retrieves information about a chunk specified by the chunk index.
        /// </summary>
        /// <param name="dset_id"> Dataset identifier.</param>
        /// <param name="fspace_id">File dataspace selection identifier.</param>
        /// <param name="index">Chunk index in the selection.</param>
        /// <param name="offset">Pointer to a one-dimensional array with a size
        /// equal to the dataset’s rank.</param>
        /// <param name="filter_mask"> Filter mask that indicates which filters
        /// were used with the chunk when written.</param>
        /// <param name="addr">Chunk address in the file.</param>
        /// <param name="size">Chunk size in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_chunk_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_chunk_info
            (hid_t dset_id, hid_t fspace_id, hsize_t index, hsize_t* offset, ref uint32_t filter_mask, ref haddr_t addr, ref hsize_t size);

        /// <summary>
        /// Retrieves information about a chunk specified by the chunk index.
        /// </summary>
        /// <param name="dset_id"> Dataset identifier.</param>
        /// <param name="fspace_id">File dataspace selection identifier.</param>
        /// <param name="index">Chunk index in the selection.</param>
        /// <param name="offset">Reference to a one-dimensional array with a size
        /// equal to the dataset’s rank.</param>
        /// <param name="filter_mask"> Filter mask that indicates which filters
        /// were used with the chunk when written.</param>
        /// <param name="addr">Chunk address in the file.</param>
        /// <param name="size">Chunk size in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_chunk_info(hid_t dset_id, hid_t fspace_id, hsize_t index, hsize_t[]? offset, ref uint32_t filter_mask, ref haddr_t addr, ref hsize_t size)
        {
            if (offset != null && !ValidateDimensions(dset_id, offset, nameof(offset), allowScalar: false))
            {
                return -1;
            }

            fixed (hsize_t* pointer = offset)
            {
                return get_chunk_info(dset_id, fspace_id, index, pointer, ref filter_mask, ref addr, ref size);
            }
        }

        /// <summary>
        /// Retrieves information about a chunk specified by its coordinates
        /// </summary>
        /// <param name="dset_id"> Dataset identifier.</param>
        /// <param name="offset">Pointer to a one-dimensional array with a size
        /// equal to the dataset’s rank.</param>
        /// <param name="filter_mask"> Filter mask that indicates which filters
        /// were used with the chunk when written.</param>
        /// <param name="addr">Chunk address in the file.</param>
        /// <param name="size">Chunk size in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_chunk_info_by_coord"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_chunk_info_by_coord
            (hid_t dset_id, hsize_t* offset, ref uint32_t filter_mask, ref haddr_t addr, ref hsize_t size);

        /// <summary>
        /// Retrieves information about a chunk specified by its coordinates
        /// </summary>
        /// <param name="dset_id"> Dataset identifier.</param>
        /// <param name="offset">Reference to a one-dimensional array with a size
        /// equal to the dataset’s rank.</param>
        /// <param name="filter_mask"> Filter mask that indicates which filters
        /// were used with the chunk when written.</param>
        /// <param name="addr">Chunk address in the file.</param>
        /// <param name="size">Chunk size in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_chunk_info_by_coord(hid_t dset_id, hsize_t[] offset, ref uint32_t filter_mask, ref haddr_t addr, ref hsize_t size)
        {
            if (!ValidateDimensions(dset_id, offset, nameof(offset), allowScalar: false))
            {
                return -1;
            }

            fixed (hsize_t* pointer = offset)
            {
                return get_chunk_info_by_coord(dset_id, pointer, ref filter_mask, ref addr, ref size);
            }
        }

        /// <summary>
        /// Determines the storage size (in bytes) of a chunk.
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// /// <param name="offset">Logical position of the chunk’s first
        /// element in the dataspace</param>
        /// <param name="chunk_bytes">The chunk size in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_chunk_storage_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_chunk_storage_size
            (hid_t dset_id, hsize_t* offset, ref hsize_t chunk_bytes);

        /// <summary>
        /// Determines the storage size (in bytes) of a chunk.
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// /// <param name="offset">Logical position of the chunk’s first
        /// element in the dataspace</param>
        /// <param name="chunk_bytes">The chunk size in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_chunk_storage_size(hid_t dset_id, hsize_t[] offset, ref hsize_t chunk_bytes)
        {
            if (!ValidateDimensions(dset_id, offset, nameof(offset), allowScalar: false))
            {
                return -1;
            }

            fixed (hsize_t* pointer = offset)
            {
                return get_chunk_storage_size(dset_id, pointer, ref chunk_bytes);
            }
        }

        /// <summary>
        /// Returns an identifier for a copy of the dataset creation property
        /// list for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga8848f14f4aba8e6160c3d8bb7f1be163
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// <returns>Returns a dataset creation property list identifier if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_create_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_create_plist(hid_t dset_id);

        /// <summary>
        /// Retrieves number of chunks that have nonempty intersection with a specified selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga8e15897dcc5799d6c09806644b492d7a
        /// </summary>
        /// <param name="dset_id">Dataset identifier.</param>
        /// <param name="fspace_id">File dataspace selection identifier.</param>
        /// <param name="nchunks">Number of chunks in the selection.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_num_chunks"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_num_chunks(hid_t dset_id, hid_t fspace_id, ref hsize_t nchunks);

        /// <summary>
        /// Returns dataset address in file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga70ce7ab523b06c6c6a93fb28e916c2b3
        /// </summary>
        /// <param name="dset_id">Dataset identifier.</param>
        /// <returns>Returns the offset in bytes; otherwise returns
        /// <code>HADDR_UNDEF</code>, a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_offset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial haddr_t get_offset(hid_t dset_id);

        /// <summary>
        /// Returns an identifier for a copy of the dataspace for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gad42a46be153d895d8c28a11ebf5a0d0a
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// <returns>Returns a dataspace identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_space"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_space(hid_t dset_id);

        /// <summary>
        /// Determines whether space has been allocated for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga7639ef5c12cb906c71670ce73b856a4c
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// <param name="allocation">Space allocation status.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_space_status"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_space_status
            (hid_t dset_id, ref space_status_t allocation);

        /// <summary>
        /// Returns the amount of storage allocated for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gafb249479a493e80891f0c7f5d8a91b00
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// <returns>Returns the amount of storage space, in bytes, allocated
        /// for the dataset, not counting metadata; otherwise returns 0 (zero).
        /// </returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_storage_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hsize_t get_storage_size(hid_t dset_id);

        /// <summary>
        /// Returns an identifier for a copy of the datatype for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga7cd04b8332e8a0939b9973fbc500cadb
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to query.</param>
        /// <returns>Returns a datatype identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dget_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_type(hid_t dset_id);

        /// <summary>
        /// Iterates over all selected elements in a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="buf">Pointer to the buffer in memory containing the
        /// elements to iterate over</param>
        /// <param name="type_id">Datatype identifier for the elements stored
        /// in <code>buf</code></param>
        /// <param name="space_id">Dataspace identifier for <code>buf</code></param>
        /// <param name="op">Function pointer to the routine to be called for
        /// each element in buf iterated over</param>
        /// <param name="op_data">Pointer to any user-defined data
        /// associated with the operation</param>
        /// <returns>Returns the return value of the last operator if it was
        /// non-zero, or zero if all elements have been processed. Otherwise
        /// returns a negative value.</returns>
        public static herr_t iterate
            (IntPtr buf, hid_t type_id, hid_t space_id,
            operator_t op, IntPtr op_data)
        {
            if (op == null)
            {
                return iterate_native(buf, type_id, space_id, IntPtr.Zero, op_data);
            }

#if NETSTANDARD2_0
            System.Exception? failure = null;
            IterateNativeCallback bridge = (elem, elemType, ndim, point, state) =>
            {
                try
                {
                    var coordinates = new hsize_t[ndim];
                    var source = (hsize_t*)point;

                    for (uint i = 0; i < ndim; i++)
                    {
                        coordinates[i] = source[i];
                    }

                    return op(elem, elemType, ndim, coordinates, state);
                }
                catch (System.Exception error)
                {
                    failure ??= error;

                    return -1;
                }
            };
            var result = iterate_native(buf, type_id, space_id, Marshal.GetFunctionPointerForDelegate<IterateNativeCallback>(bridge), op_data);

            GC.KeepAlive(bridge);

            if (failure != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }

            return result;
#else
            var context = new IterateContext { CallbackHandle = GCHandle.Alloc(op), OpData = op_data };
            herr_t result;

            try
            {
                var callbackPtr = (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, hid_t, uint, hsize_t*, IntPtr, herr_t>)&IterateCallback;
                result = iterate_native(buf, type_id, space_id, callbackPtr, (IntPtr)(&context));
                if (context.FailureHandle.IsAllocated)
                {
                    CallbackBridge.Rethrow(context.FailureHandle.Target as Exception);
                }
            }
            finally
            {
                context.CallbackHandle.Free();
                if (context.FailureHandle.IsAllocated)
                {
                    context.FailureHandle.Free();
                }
            }

            return result;
#endif
        }

#if NETSTANDARD2_0
        /// <summary>
        /// Receives borrowed element coordinates as an unmanaged pointer during legacy dataset iteration.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate herr_t IterateNativeCallback(IntPtr elem, hid_t type_id, uint ndim, IntPtr point, IntPtr op_data);
#else
        /// <summary>
        /// Holds stack-allocated caller state for the unmanaged dataset-iteration callback bridge.
        /// </summary>
        private struct IterateContext
        {
            internal GCHandle CallbackHandle;
            internal GCHandle FailureHandle;
            internal IntPtr OpData;
        }

        /// <summary>
        /// Marshals native coordinate arrays explicitly so dataset iteration works under NativeAOT without runtime SizeParamIndex marshalling.
        /// </summary>
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static herr_t IterateCallback(IntPtr elem, hid_t type_id, uint ndim, hsize_t* point, IntPtr contextPtr)
        {
            var context = (IterateContext*)contextPtr;

            try
            {
                var coordinates = ndim == 0 ? Array.Empty<hsize_t>() : new ReadOnlySpan<hsize_t>(point, checked((int)ndim)).ToArray();

                return CallbackBridge.Target<operator_t>(context->CallbackHandle)(elem, type_id, ndim, coordinates, context->OpData);
            }
            catch (System.Exception error)
            {
                if (!context->FailureHandle.IsAllocated)
                {
                    context->FailureHandle = GCHandle.Alloc(error);
                }

                return -1;
            }
        }
#endif

        /// <summary>
        /// Invokes the native <c>H5Diterate</c> entry point with a pointer-sized callback address.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Diterate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t iterate_native
            (IntPtr buf, hid_t type_id, hid_t space_id, IntPtr op, IntPtr op_data);

        /// <summary>
        /// Opens an existing dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga04198c4cf0b849ed3a8921f6c7169ee2
        /// </summary>
        /// <param name="file_id">Location identifier</param>
        /// <param name="name">Dataset name</param>
        /// <param name="dapl_id">Dataset access property list</param>
        /// <returns>Returns a dataset identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dopen2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t file_id, byte[] name, hid_t dapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an existing dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="file_id">Location identifier</param>
        /// <param name="name">Dataset name</param>
        /// <param name="dapl_id">Dataset access property list</param>
        /// <returns>Returns a dataset identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>The dataset name is encoded as UTF-8 for the duration of the call.</remarks>
#if NETSTANDARD2_0
        public static hid_t open(hid_t file_id, string name, hid_t dapl_id = H5P.DEFAULT)
        {
            if (name == null)
            {
                return open_native(file_id, null, dapl_id);
            }

            // A UTF-16 code unit needs at most three UTF-8 bytes for valid input.
            const int shortNameLimit = 85;
            StrictUtf8.RejectNul(name);
            var encoding = StrictUtf8.Encoding;
            fixed (char* source = name)
            {
                if (name.Length <= shortNameLimit)
                {
                    byte* utf8 = stackalloc byte[shortNameLimit * 3 + 1];
                    var length = encoding.GetBytes(source, name.Length, utf8, shortNameLimit * 3);
                    utf8[length] = 0;
                    return open_native(file_id, utf8, dapl_id);
                }

                var lengthInBytes = encoding.GetByteCount(name);
                var buffer = new byte[checked(lengthInBytes + 1)];
                fixed (byte* utf8 = buffer)
                {
                    encoding.GetBytes(source, name.Length, utf8, lengthInBytes);
                    return open_native(file_id, utf8, dapl_id);
                }
            }
        }

        /// <summary>Opens a dataset using a synchronous, borrowed UTF-8 name buffer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dopen2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial hid_t open_native(hid_t file_id, byte* name, hid_t dapl_id);
#else
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dopen2", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t file_id, string name, hid_t dapl_id = H5P.DEFAULT);
#endif

        /// <summary>
        /// Reads raw data from a dataset into a buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga8287d5a7be7b8e55ffeff68f7d26811c
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset read from.</param>
        /// <param name="mem_type_id">Identifier of the memory datatype.</param>
        /// <param name="mem_space_id">Identifier of the memory dataspace.</param>
        /// <param name="file_space_id">Identifier of the dataset's dataspace
        /// in the file.</param>
        /// <param name="plist_id">Identifier of a transfer property list for
        /// this I/O operation.</param>
        /// <param name="buf">Buffer to receive data read from file.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dread"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t read
            (hid_t dset_id, hid_t mem_type_id, hid_t mem_space_id, hid_t file_space_id, hid_t plist_id, IntPtr buf);

        /// <summary>
        /// Reads a raw data chunk directly from a dataset in a file into a buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gad3b9b3024ca4ab7eb7fe6872088398f3
        /// </summary>
        /// <param name="dset_id">Identifier for the dataset to be read</param>
        /// <param name="dxpl_id">Transfer property list identifier for this
        /// I/O operation</param>
        /// <param name="filter_mask">Mask for identifying the filters used
        /// with the chunk</param>
        /// <param name="offset">Logical position of the chunk’s first element
        /// in the dataspace. This must reference the first element of storage
        /// holding one coordinate per dataset dimension. The array overload checks
        /// the length with extra metadata calls, so this overload suits tight loops over small chunks.</param>
        /// <param name="buf">Buffer containing the chunk read from the dataset</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dread_chunk1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t read_chunk
            (hid_t dset_id, hid_t dxpl_id, ref hsize_t offset, ref uint32_t filter_mask, IntPtr buf);

        /// <summary>
        /// Reads a raw data chunk directly from a dataset in a file into a buffer.
        /// </summary>
        /// <param name="dset_id">Identifier for the dataset to be read</param>
        /// <param name="dxpl_id">Transfer property list identifier for this
        /// I/O operation</param>
        /// <param name="offset">Logical position of the chunk’s first element
        /// in the dataspace, one coordinate per dataset dimension.</param>
        /// <param name="filter_mask">Mask for identifying the filters used
        /// with the chunk</param>
        /// <param name="buf">Buffer containing the chunk read from the dataset</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentNullException">The offset array is null.</exception>
        /// <exception cref="ArgumentException">The offset array has fewer elements than the dataset has dimensions.</exception>
        public static herr_t read_chunk
            (hid_t dset_id, hid_t dxpl_id, hsize_t[] offset, ref uint32_t filter_mask, IntPtr buf)
        {
            if (!ValidateDimensions(dset_id, offset, nameof(offset), allowScalar: false))
            {
                return -1;
            }

            fixed (hsize_t* offsetPtr = offset)
            {
                return read_chunk(dset_id, dxpl_id, ref *offsetPtr, ref filter_mask, buf);
            }
        }

        /// <summary>
        /// Rejects coordinate arrays shorter than the dataset rank before native code reads them.
        /// </summary>
        private static bool ValidateDimensions(hid_t dset_id, hsize_t[] offset, string parameter, bool allowScalar)
        {
            if (offset == null)
            {
                throw new ArgumentNullException(parameter);
            }

            var space = get_space(dset_id);
            if (space < 0)
            {
                return false;
            }

            try
            {
                var rank = H5S.get_simple_extent_ndims(space);
                if (rank < 0)
                {
                    return false;
                }

                if (rank == 0 && !allowScalar)
                {
                    ErrorScope.Fail("A scalar or null dataset has no chunks.");
                    return false;
                }

                if (offset.Length < rank)
                {
                    throw new ArgumentException("The array must contain one value per dataset dimension.", parameter);
                }

                return true;
            }
            finally
            {
                using (ErrorScope.Preserve()) H5S.close(space);
            }
        }

        /// <summary>
        /// Refreshes all buffers associated with a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga3c1ea7e5db3f62d9cf03dd62d1fb08da
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to be refreshed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Drefresh"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t refresh(hid_t dset_id);

        /// <summary>
        /// Scatters data into a selection within a memory buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga3525b15235ba1fd415f988899e48dc5c
        /// </summary>
        /// <param name="op">Callback function which provides data to be
        /// scattered.</param>
        /// <param name="op_data">User-defined pointer to data required by op.</param>
        /// <param name="type_id">Identifier for the datatype describing the
        /// data in both the source and definition buffers. This is only used
        /// to calculate the element size.</param>
        /// <param name="dst_space_id">Identifier for the dataspace describing
        /// both the dimensions of the destination buffer and the selection
        /// within the destination buffer that data will be scattered to.</param>
        /// <param name="dst_buf">Destination buffer which the data will be
        /// scattered to.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t scatter
            (scatter_func_t op, IntPtr op_data, hid_t type_id, hid_t dst_space_id, IntPtr dst_buf) =>
            CallbackBridge.InvokeScatter(op, op_data, (type_id, dst_space_id, dst_buf),
                static (s, cb, ctx) => scatter_native(cb, ctx, s.type_id, s.dst_space_id, s.dst_buf));

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dscatter"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t scatter_native
            (IntPtr op, IntPtr op_data, hid_t type_id, hid_t dst_space_id, IntPtr dst_buf);

        /// <summary>
        /// Changes the sizes of a dataset’s dimensions.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html
        /// </summary>
        /// <param name="dset_id">Dataset identifier</param>
        /// <param name="size">Array containing the new magnitude of each
        /// dimension of the dataset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_extent(hid_t dset_id, hsize_t[] size)
        {
            if (size != null && !ValidateDimensions(dset_id, size, nameof(size), allowScalar: true))
            {
                return -1;
            }

            fixed (hsize_t* pointer = size)
            {
                return set_extent(dset_id, pointer);
            }
        }

        /// <summary>
        /// Changes the sizes of a dataset’s dimensions.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#gad31e1e0129f4520c531ce524de2a056f
        /// </summary>
        /// <param name="dset_id">Dataset identifier</param>
        /// <param name="size">Array containing the new magnitude of each
        /// dimension of the dataset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dset_extent"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_extent(hid_t dset_id, hsize_t* size);

        /// <summary>
        /// Determines the number of bytes required to store variable-length
        /// (VL) data.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga0e97bbd8a8ee4a8b5b78ccce8547ce76
        /// </summary>
        /// <param name="dataset_id">Identifier of the dataset to query.</param>
        /// <param name="type_id">Datatype identifier.</param>
        /// <param name="space_id">Dataspace identifier.</param>
        /// <param name="size">The size in bytes of the memory buffer required
        /// to store the VL data.</param>
        /// <returns>Returns non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dvlen_get_buf_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t vlen_get_buf_size
            (hid_t dataset_id, hid_t type_id, hid_t space_id, ref hsize_t size);

        /// <summary>
        /// Reclaims variable-length (VL) datatype memory buffers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga222a2fd93868e2524b2e42c3c6146119
        /// </summary>
        /// <param name="type_id">Identifier of the datatype.</param>
        /// <param name="space_id">Identifier of the dataspace.</param>
        /// <param name="plist_id">Identifier of the property list used to
        /// create the buffer.</param>
        /// <param name="buf">Pointer to the buffer to be reclaimed.</param>
        /// <returns>Returns non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dvlen_reclaim"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t vlen_reclaim
            (hid_t type_id, hid_t space_id, hid_t plist_id, IntPtr buf);

        /// <summary>
        /// Writes raw data from a buffer to a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga98f44998b67587662af8b0d8a0a75906
        /// </summary>
        /// <param name="dset_id">Identifier of the dataset to write to.</param>
        /// <param name="mem_type_id">Identifier of the memory datatype.</param>
        /// <param name="mem_space_id">Identifier of the memory dataspace.</param>
        /// <param name="file_space_id">Identifier of the dataset's dataspace
        /// in the file.</param>
        /// <param name="plist_id">Identifier of a transfer property list for
        /// this I/O operation.</param>
        /// <param name="buf">Buffer with data to be written to the file.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dwrite"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t write
            (hid_t dset_id, hid_t mem_type_id, hid_t mem_space_id, hid_t file_space_id, hid_t plist_id, IntPtr buf);

        /// <summary>
        /// Writes a raw data chunk from a buffer directly to a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d.html#ga416ccd200929b11386a10e9024977109
        /// </summary>
        /// <param name="dset_id">Identifier for the dataset to write to</param>
        /// <param name="dxpl_id">UNUSED</param>
        /// <param name="filter_mask">Mask for identifying the filters in use</param>
        /// <param name="offset">Logical position of the chunk’s first element
        /// in the dataspace. This must reference the first element of storage
        /// holding one coordinate per dataset dimension. The array overload checks
        /// the length with extra metadata calls, so this overload suits tight loops over small chunks.</param>
        /// <param name="data_size">Size of the actual data to be written in
        /// bytes</param>
        /// <param name="buf">Buffer containing data to be written to the file</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dwrite_chunk"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t write_chunk
            (hid_t dset_id, hid_t dxpl_id, uint32_t filter_mask, ref hsize_t offset, size_t data_size, IntPtr buf);

        /// <summary>
        /// Writes a raw data chunk from a buffer directly to a dataset.
        /// </summary>
        /// <param name="dset_id">Identifier for the dataset to write to</param>
        /// <param name="dxpl_id">Transfer property list identifier for this I/O operation</param>
        /// <param name="filter_mask">Mask for identifying the filters in use</param>
        /// <param name="offset">Logical position of the chunk’s first element
        /// in the dataspace, one coordinate per dataset dimension.</param>
        /// <param name="data_size">Size of the actual data to be written in
        /// bytes</param>
        /// <param name="buf">Buffer containing data to be written to the file</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentNullException">The offset array is null.</exception>
        /// <exception cref="ArgumentException">The offset array has fewer elements than the dataset has dimensions.</exception>
        public static herr_t write_chunk
            (hid_t dset_id, hid_t dxpl_id, uint32_t filter_mask, hsize_t[] offset, size_t data_size, IntPtr buf)
        {
            if (!ValidateDimensions(dset_id, offset, nameof(offset), allowScalar: false))
            {
                return -1;
            }

            fixed (hsize_t* offsetPtr = offset)
            {
                return write_chunk(dset_id, dxpl_id, filter_mask, ref *offsetPtr, data_size, buf);
            }
        }

    }
}
