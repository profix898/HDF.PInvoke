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
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using hssize_t = System.Int64;
using htri_t = System.Int32;
using size_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 dataspace and selection operations.
    /// </summary>
    public unsafe sealed partial class H5S
    {
        /// <summary>Creates a stateless H5S instance for compatibility. Call the API directly through <see cref="H5S"/>.</summary>
        public H5S() { }

        // Define atomic datatypes
        /// <summary>
        /// Uses the complete file dataspace or its corresponding memory selection, as defined by the calling I/O operation.
        /// </summary>
        public const int ALL = 0;

        /// <summary>Uses contiguous packed memory for the selected file elements.</summary>
        public const int BLOCK = 1;

        /// <summary>Uses the file selection configured on the dataset transfer property list.</summary>
        /// <remarks>First call <c>H5P.set_dataset_io_hyperslab_selection</c> on a non-default transfer list.
        /// Passing an unset selection to native pointer overloads can terminate the process.</remarks>
        public const int PLIST = 2;

        /// <summary>
        /// The maximum-dimension sentinel allowing a dataspace dimension to grow without a fixed bound.
        /// </summary>
        public const hsize_t UNLIMITED = unchecked((hsize_t)(-1));

        /// <summary>
        /// Define user-level maximum number of dimensions
        /// </summary>
        public const int MAX_RANK = 32;

        /// <summary>
        /// Different types of dataspaces
        /// </summary>
        public enum class_t
        {
            /// <summary>
            /// error [value = -1].
            /// </summary>
            NO_CLASS = -1,

            /// <summary>
            /// scalar variable [value = 0].
            /// </summary>
            SCALAR = 0,

            /// <summary>
            /// simple data space [value = 1].
            /// </summary>
            SIMPLE = 1,

            /// <summary>
            /// null data space [value = 2].
            /// </summary>
            NULL = 2
        }

        /// <summary>
        /// Different ways of combining selections
        /// </summary>
        public enum seloper_t
        {
            /// <summary>
            /// error
            /// </summary>
            NOOP = -1,

            /// <summary>
            /// Select "set" operation
            /// </summary>
            SET = 0,

            /// <summary>
            /// Binary "or" operation for hyperslabs
            /// (add new selection to existing selection)
            /// Original region:  AAAAAAAAAA
            /// New region:             BBBBBBBBBB
            /// A or B:           CCCCCCCCCCCCCCCC
            /// </summary>
            OR,

            /// <summary>
            /// Binary "and" operation for hyperslabs
            /// (only leave overlapped regions in selection)
            /// Original region:  AAAAAAAAAA
            /// New region:             BBBBBBBBBB
            /// A and B:                CCCC
            /// </summary>
            AND,

            /// <summary>
            /// Binary "xor" operation for hyperslabs
            /// (only leave non-overlapped regions in selection)
            /// Original region:  AAAAAAAAAA
            /// New region:             BBBBBBBBBB
            /// A xor B:          CCCCCC    CCCCCC
            /// </summary>
            XOR,

            /// <summary>
            /// Binary "not" operation for hyperslabs
            /// (only leave non-overlapped regions in original selection)
            /// Original region:  AAAAAAAAAA
            /// New region:             BBBBBBBBBB
            /// A not B:          CCCCCC
            /// </summary>
            NOTB,

            /// <summary>
            /// Binary "not" operation for hyperslabs
            /// (only leave non-overlapped regions in new selection)
            /// Original region:  AAAAAAAAAA
            /// New region:             BBBBBBBBBB
            /// B not A:                    CCCCCC
            /// </summary>
            NOTA,

            /// <summary>
            /// Append elements to end of point selection
            /// </summary>
            APPEND,

            /// <summary>
            /// Prepend elements to beginning of point selection
            /// </summary>
            PREPEND,

            /// <summary>
            /// Invalid upper bound on selection operations
            /// </summary>
            INVALID
        }

        /// <summary>
        /// Enumerated type for the type of selection
        /// </summary>
        public enum sel_type
        {
            /// <summary>
            /// Error
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Nothing selected
            /// </summary>
            NONE = 0,

            /// <summary>
            /// Sequence of points selected
            /// </summary>
            POINTS = 1,

            /// <summary>
            /// "New-style" hyperslab selection defined
            /// </summary>
            HYPERSLABS = 2,

            /// <summary>
            /// Entire extent selected
            /// </summary>
            ALL = 3,

            /// <summary>
            /// The number of selection types; this sentinel is not a usable selection.
            /// </summary>
            N
        }

        /// <summary>
        /// Releases and terminates access to a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga2b53128a39c8f104c1c9c2a91590fcc1
        /// </summary>
        /// <param name="space_id">Identifier of dataspace to release.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t space_id);

        /// <summary>
        /// Creates an exact copy of a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gae5e26a8f8191768a600d40ec518ed66b
        /// </summary>
        /// <param name="space_id">Identifier of dataspace to copy.</param>
        /// <returns>Returns a dataspace identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Scopy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t copy(hid_t space_id);

        /// <summary>
        /// Creates a new dataspace of a specified type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gabee514327cba34ca9951b24fa14fb083
        /// </summary>
        /// <param name="type">Type of dataspace to be created.</param>
        /// <returns>Returns a dataspace identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Screate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create(class_t type);

        /// <summary>
        /// Creates a new simple dataspace and opens it for access.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="rank">Number of dimensions of dataspace.</param>
        /// <param name="dims">Array specifying the size of each dimension.</param>
        /// <param name="maxdims">Array specifying the maximum size of each
        /// dimension.</param>
        /// <returns>Returns a dataspace identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A supplied dimension array contains fewer entries than the rank.</exception>
        public static hid_t create_simple(int rank, hsize_t[] dims, hsize_t[]? maxdims)
        {
            if (dims != null && dims.Length < rank) throw new ArgumentException("Supply one dimension per axis.", nameof(dims));
            if (maxdims != null && maxdims.Length < rank) throw new ArgumentException("Supply one maximum dimension per axis.", nameof(maxdims));

            fixed (hsize_t* dimensions = dims, maximum = maxdims)
            {
                return create_simple(rank, dimensions, maximum);
            }
        }

        /// <summary>
        /// Creates a new simple dataspace and opens it for access.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga8e35eea5738b4805856eac7d595254ae
        /// </summary>
        /// <param name="rank">Number of dimensions of dataspace.</param>
        /// <param name="dims">Array specifying the size of each dimension.</param>
        /// <param name="maxdims">Array specifying the maximum size of each
        /// dimension.</param>
        /// <returns>Returns a dataspace identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Screate_simple"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_simple(int rank, hsize_t* dims, hsize_t* maxdims);

        /// <summary>
        /// Decode a binary object description of data space and return a new
        /// object handle.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <remarks>HDF5 receives no buffer length and reads past the end of truncated data. Pass only complete data from a trusted source.</remarks>
        /// <param name="buf">Buffer for the data space object to be decoded.</param>
        /// <returns>Returns an object ID(non-negative) if successful;
        /// otherwise returns a negative value.</returns>
        public static hid_t decode(byte[] buf)
        {
            fixed (byte* ptr = buf)
            {
                return decode_native(ptr);
            }
        }

        /// <summary>Imports native dataspace decoding using a raw byte pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sdecode"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial hid_t decode_native(byte* buf);

        /// <summary>
        /// Encode a data space object description into a binary buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="obj_id">Identifier of the object to be encoded.</param>
        /// <param name="buf">Buffer for the object to be encoded into. If the
        /// provided buffer is <code>NULL</code>, only the size of buffer
        /// needed is returned through <paramref name="nalloc"/>.</param>
        /// <param name="nalloc">The size of the allocated buffer or the size
        /// of the buffer needed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t encode
            (hid_t obj_id, byte[]? buf, ref size_t nalloc)
        {
            if (buf != null && (nalloc.ToInt64() < 0 || nalloc.ToInt64() > buf.LongLength))
            {
                throw new ArgumentOutOfRangeException(nameof(nalloc));
            }

            fixed (byte* ptr = buf)
            {
                return encode_native(obj_id, ptr, ref nalloc);
            }
        }

        /// <summary>Imports native dataspace encoding using a raw byte pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sencode1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t encode_native(hid_t obj_id, byte* buf, ref size_t nalloc);

        /// <summary>
        /// Copies the extent of a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga0eae5447eaabaa9444fac0464cd1b8d5
        /// </summary>
        /// <param name="dest_space_id">The identifier for the dataspace to
        /// which the extent is copied.</param>
        /// <param name="source_space_id">The identifier for the dataspace from
        /// which the extent is copied.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sextent_copy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t extent_copy
            (hid_t dest_space_id, hid_t source_space_id);

        /// <summary>
        /// Determines whether two dataspace extents are equal.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gae58bca0c154ceaed9ad36c58c78e145c
        /// </summary>
        /// <param name="space1_id">First dataspace identifier.</param>
        /// <param name="space2_id">Second dataspace identifier.</param>
        /// <returns>Returns 1 if equal, 0 if unequal, if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sextent_equal"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t extent_equal
            (hid_t space1_id, hid_t space2_id);

        /// <summary>
        /// Retrieves a regular hyperslab selection. Each output array receives one value per
        /// dimension. Pass <see langword="null"/> or an empty array to omit an output.
        /// </summary>
        /// <param name="space_id">The identifier of the dataspace.</param>
        /// <param name="start">Offset of the start of the regular hyperslab.</param>
        /// <param name="stride">Stride of the regular hyperslab.</param>
        /// <param name="count">Number of blocks in the regular hyperslab.</param>
        /// <param name="block">Size of a block in the regular hyperslab.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>If a hyperslab selection is originally regular, then
        /// becomes irregular through selection operations, and then becomes
        /// regular again, the final regular selection may be equivalent but
        /// not identical to the original regular selection.</remarks>
        public static herr_t get_regular_hyperslab
            (hid_t space_id, hsize_t[]? start, hsize_t[]? stride, hsize_t[]? count, hsize_t[]? block) =>
            H5Sget_regular_hyperslab(space_id, start, stride, count, block);

        /// <inheritdoc cref="get_regular_hyperslab(long, ulong[], ulong[], ulong[], ulong[])"/>
        public static herr_t H5Sget_regular_hyperslab
            (hid_t space_id, hsize_t[]? start, hsize_t[]? stride, hsize_t[]? count, hsize_t[]? block)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(start?.Length ?? 0, (ulong)rank, nameof(start), optional: true);
            BufferCapacity.Require(stride?.Length ?? 0, (ulong)rank, nameof(stride), optional: true);
            BufferCapacity.Require(count?.Length ?? 0, (ulong)rank, nameof(count), optional: true);
            BufferCapacity.Require(block?.Length ?? 0, (ulong)rank, nameof(block), optional: true);

            fixed (hsize_t* startPtr = start, stridePtr = stride, countPtr = count, blockPtr = block)
            {
                return get_regular_hyperslab_native(space_id, startPtr, stridePtr, countPtr, blockPtr);
            }
        }

        /// <summary>Imports regular hyperslab retrieval using coordinate pointers.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_regular_hyperslab"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t get_regular_hyperslab_native(hid_t space_id, hsize_t* start, hsize_t* stride, hsize_t* count, hsize_t* block);

        /// <summary>
        /// Gets the bounding box containing the current selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Identifier of dataspace to query.</param>
        /// <param name="start">Starting coordinates of the bounding box.</param>
        /// <param name="end">Ending coordinates of the bounding box, i.e.,
        /// the coordinates of the diagonally opposite corner.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>The <code>start</code> and <code>end</code> buffers must
        /// be large enough to hold the dataspace rank number of coordinates.</remarks>
        public static herr_t get_select_bounds
            (hid_t space_id, hsize_t[] start, hsize_t[] end)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(start?.Length ?? 0, (ulong)rank, nameof(start));
            BufferCapacity.Require(end?.Length ?? 0, (ulong)rank, nameof(end));

            fixed (hsize_t* startPtr = start, endPtr = end)
            {
                return get_select_bounds_native(space_id, startPtr, endPtr);
            }
        }

        /// <summary>Imports selection bounding-box retrieval using coordinate pointers.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_bounds"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t get_select_bounds_native(hid_t space_id, hsize_t* start, hsize_t* end);

        /// <summary>
        /// Gets the number of points in the current point selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga217b839584cd7c7995b47fc30fe92f4c
        /// </summary>
        /// <param name="space_id">Identifier of dataspace to query.</param>
        /// <returns>Returns the number of points in the current dataspace
        /// point selection if successful. Otherwise returns a negative
        /// value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_elem_npoints"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hssize_t get_select_elem_npoints(hid_t space_id);

        /// <summary>
        /// Gets the list of points in a point selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Dataspace identifier of selection to query.</param>
        /// <param name="startpoint">Element point to start with.</param>
        /// <param name="numpoints">Number of element points to get.</param>
        /// <param name="buf">List of element points selected.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_select_elem_pointlist
            (hid_t space_id, hsize_t startpoint, hsize_t numpoints, hsize_t[] buf)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(buf?.Length ?? 0, checked(numpoints * (ulong)rank), nameof(buf));

            fixed (hsize_t* bufPtr = buf)
            {
                return get_select_elem_pointlist_native(space_id, startpoint, numpoints, bufPtr);
            }
        }

        /// <summary>Imports point-selection coordinate retrieval using a coordinate pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_elem_pointlist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t get_select_elem_pointlist_native(hid_t space_id, hsize_t startpoint, hsize_t numpoints, hsize_t* buf);

        /// <summary>
        /// Gets the list of hyperslab blocks in a hyperslab selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Dataspace identifier of selection to query.</param>
        /// <param name="startblock">Hyperslab block to start with.</param>
        /// <param name="numblocks">Number of hyperslab blocks to get.</param>
        /// <param name="buf">List of hyperslab blocks selected.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        public static herr_t get_select_hyper_blocklist
            (hid_t space_id, hsize_t startblock, hsize_t numblocks, hsize_t[] buf)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(buf?.Length ?? 0, checked(2UL * numblocks * (ulong)rank), nameof(buf));

            fixed (hsize_t* bufPtr = buf)
            {
                return get_select_hyper_blocklist_native(space_id, startblock, numblocks, bufPtr);
            }
        }

        /// <summary>Imports hyperslab-block coordinate retrieval using a coordinate pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_hyper_blocklist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t get_select_hyper_blocklist_native(hid_t space_id, hsize_t startblock, hsize_t numblocks, hsize_t* buf);

        /// <summary>
        /// Get number of hyperslab blocks in a hyperslab selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gad873b2f3b82ee8c426c26ceeb1c67f86
        /// </summary>
        /// <param name="space_id">Identifier of dataspace to query.</param>
        /// <returns>Returns the number of hyperslab blocks in a hyperslab
        /// selection if successful. Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_hyper_nblocks"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hssize_t get_select_hyper_nblocks(hid_t space_id);

        /// <summary>
        /// Determines the number of elements in a dataspace selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga1a44dde97206f40f366f99d9c39b6046
        /// </summary>
        /// <param name="space_id">Dataspace identifier.</param>
        /// <returns>Returns the number of elements in the selection if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_npoints"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hssize_t get_select_npoints(hid_t space_id);

        /// <summary>
        /// Determines the type of the dataspace selection.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga51ae555e5b2492d95c7fefab2e0d5018
        /// </summary>
        /// <param name="space_id">Dataspace identifier.</param>
        /// <returns>Returns the dataspace selection type, a value of the
        /// enumerated datatype <code>H5S.sel_type</code>, if successful.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_select_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial sel_type get_select_type(hid_t space_id);

        /// <summary>
        /// Retrieves dataspace dimension size and maximum size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Identifier of the dataspace object to query</param>
        /// <param name="dims">Pointer to array to store the size of each dimension.</param>
        /// <param name="maxdims">Pointer to array to store the maximum size of each dimension.</param>
        /// <returns>Returns the number of dimensions in the dataspace if
        /// successful; otherwise returns a negative value.</returns>
        /// <remarks>Either or both of <paramref name="dims"/> and
        /// <paramref name="maxdims"/> may be <code>NULL</code>.</remarks>
        public static int get_simple_extent_dims(hid_t space_id, hsize_t[]? dims, hsize_t[]? maxdims)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(dims?.Length ?? 0, (ulong)rank, nameof(dims), optional: true);
            BufferCapacity.Require(maxdims?.Length ?? 0, (ulong)rank, nameof(maxdims), optional: true);

            fixed (hsize_t* current = dims, maximum = maxdims)
            {
                return get_simple_extent_dims(space_id, current, maximum);
            }
        }

        /// <summary>
        /// Retrieves dataspace dimension size and maximum size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gac494409b615d8e67c5edd9eb2848b2f3
        /// </summary>
        /// <param name="space_id">Identifier of the dataspace object to query</param>
        /// <param name="dims">Pointer to array to store the size of each dimension.</param>
        /// <param name="maxdims">Pointer to array to store the maximum size of each dimension.</param>
        /// <returns>Returns the number of dimensions in the dataspace if
        /// successful; otherwise returns a negative value.</returns>
        /// <remarks>Either or both of <paramref name="dims"/> and
        /// <paramref name="maxdims"/> may be <code>NULL</code>.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_simple_extent_dims"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_simple_extent_dims(
            hid_t space_id, hsize_t* dims, hsize_t* maxdims);

        /// <summary>
        /// Determines the dimensionality of a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gae5282a81692b80b5b19dd12d05b9b28e
        /// </summary>
        /// <param name="space_id">Identifier of the dataspace</param>
        /// <returns>Returns the number of dimensions in the dataspace if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_simple_extent_ndims"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_simple_extent_ndims(hid_t space_id);

        /// <summary>
        /// Determines the number of elements in a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga9d369fe1e01a95710d320bc5fd32cf83
        /// </summary>
        /// <param name="space_id">Identifier of the dataspace object to query</param>
        /// <returns>Returns the number of elements in the dataspace if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_simple_extent_npoints"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hssize_t get_simple_extent_npoints(hid_t space_id);

        /// <summary>
        /// Determines the current class of a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gaf63af02b385e80c8c10b1c43763c251f
        /// </summary>
        /// <param name="space_id">Dataspace identifier.</param>
        /// <returns>Returns a dataspace class name if successful; otherwise
        /// <code>H5S.class_t.NO_CLASS</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sget_simple_extent_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial class_t get_simple_extent_type(hid_t space_id);

        /// <summary>
        /// Determines whether a hyperslab selection is regular.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga8a5bc33fae4be442093329f2cfec3f49
        /// </summary>
        /// <param name="spaceid">The identifier of the dataspace.</param>
        /// <returns>Returns <code>TRUE</code> or <code>FALSE</code> for
        /// hyperslab selection if successful. Returns <code>FAIL</code>on
        /// error or when querying other selection types such as point
        /// selection.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sis_regular_hyperslab"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t is_regular_hyperslab(hid_t spaceid);

        /// <summary>
        /// Determines whether a dataspace is a simple dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gab0b1560f7c8402986f332522e2adae1d
        /// </summary>
        /// <param name="space_id">Identifier of the dataspace to query</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, or 0 (zero), for <code>FALSE</code>. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sis_simple"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t is_simple(hid_t space_id);

        /// <summary>
        /// Sets the offset of a simple dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">The identifier for the dataspace object to
        /// reset.</param>
        /// <param name="offset">The offset at which to position the selection.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>The offset array must be the same number of elements as
        /// the number of dimensions for the dataspace. If the offset array is
        /// set to <code>NULL</code>, the offset for the dataspace is reset
        /// to 0.</remarks>
        public static herr_t offset_simple
            (hid_t space_id, hssize_t[]? offset)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(offset?.Length ?? 0, (ulong)rank, nameof(offset), optional: true);

            fixed (hssize_t* offsetPtr = offset)
            {
                return offset_simple_native(space_id, offsetPtr);
            }
        }

        /// <summary>Imports simple dataspace offset updates using a signed coordinate pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Soffset_simple"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t offset_simple_native(hid_t space_id, hssize_t* offset);

        /// <summary>
        /// Selects an entire dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gae183b79831506fd4b0c3ba9821eab33e
        /// </summary>
        /// <param name="dspace_id">The identifier for the dataspace for which
        /// the selection is being made.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sselect_all"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t select_all(hid_t dspace_id);

        /// <summary>
        /// Selects array elements to be included in the selection for a
        /// dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Identifier of the dataspace.</param>
        /// <param name="op">Operator specifying how the new selection is to be
        /// combined with the existing selection for the dataspace.</param>
        /// <param name="num_elements">Number of elements to be selected.</param>
        /// <param name="coord">A pointer to a buffer containing a serialized
        /// copy of a 2-dimensional array of zero-based values specifying the
        /// coordinates of the elements in the point selection.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t select_elements
            (hid_t space_id, seloper_t op, size_t num_elements, hsize_t[] coord)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(coord?.Length ?? 0, checked((ulong)num_elements.ToInt64() * (ulong)rank), nameof(coord));

            fixed (hsize_t* coordPtr = coord)
            {
                return select_elements_native(space_id, op, num_elements, coordPtr);
            }
        }

        /// <summary>Imports point-selection updates using a coordinate pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sselect_elements"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t select_elements_native(hid_t space_id, seloper_t op, size_t num_elements, hsize_t* coord);

        /// <summary>
        /// Selects a hyperslab region to add to the current selected region.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Identifier of dataspace selection to modify</param>
        /// <param name="op">Operation to perform on current selection.</param>
        /// <param name="start">Offset of start of hyperslab</param>
        /// <param name="stride">Distance between successive block starts in each dimension.</param>
        /// <param name="count">Number of blocks in each dimension.</param>
        /// <param name="block">Size of block in hyperslab.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t select_hyperslab(hid_t space_id, seloper_t op, hsize_t[] start, hsize_t[]? stride, hsize_t[] count, hsize_t[]? block)
        {
            var rank = get_simple_extent_ndims(space_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(start?.Length ?? 0, (ulong)rank, nameof(start));
            BufferCapacity.Require(stride?.Length ?? 0, (ulong)rank, nameof(stride), optional: true);
            BufferCapacity.Require(count?.Length ?? 0, (ulong)rank, nameof(count));
            BufferCapacity.Require(block?.Length ?? 0, (ulong)rank, nameof(block), optional: true);

            fixed (hsize_t* first = start, step = stride, blocks = count, size = block)
            {
                return select_hyperslab(space_id, op, first, step, blocks, size);
            }
        }

        /// <summary>
        /// Selects a hyperslab region to add to the current selected region.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga6adfdf1b95dc108a65bf66e97d38536d
        /// </summary>
        /// <param name="space_id">Identifier of dataspace selection to modify</param>
        /// <param name="op">Operation to perform on current selection.</param>
        /// <param name="start">Offset of start of hyperslab</param>
        /// <param name="stride">Distance between successive block starts in each dimension.</param>
        /// <param name="count">Number of blocks in each dimension.</param>
        /// <param name="block">Size of block in hyperslab.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sselect_hyperslab"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t select_hyperslab(hid_t space_id, seloper_t op, hsize_t* start, hsize_t* stride, hsize_t* count, hsize_t* block);

        /// <summary>
        /// Resets the selection region to include no elements.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gac59773d4a0953cb2db0ed57a05699095
        /// </summary>
        /// <param name="space_id">The identifier for the dataspace in which
        /// the selection is being reset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sselect_none"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t select_none(hid_t space_id);

        /// <summary>
        /// Verifies that the selection is within the extent of the dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#ga1abfdec1248c262ca8791b5308e67d4b
        /// </summary>
        /// <param name="space_id">Identifier for the dataspace being queried.</param>
        /// <returns>Returns a positive value, for <code>TRUE</code>, if the
        /// selection is contained within the extent or 0 (zero), for
        /// <code>FALSE</code>, if it is not. Returns a negative value on error
        /// conditions such as the selection or extent not being defined.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sselect_valid"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t select_valid(hid_t space_id);

        /// <summary>
        /// Removes the extent from a dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html#gacf8a5c48d7b7edb5ff73d9d02dbd073d
        /// </summary>
        /// <param name="space_id">The identifier for the dataspace from which
        /// the extent is to be removed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sset_extent_none"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_extent_none(hid_t space_id);

        /// <summary>
        /// Sets or resets the size of an existing dataspace.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_s.html
        /// </summary>
        /// <param name="space_id">Dataspace identifier.</param>
        /// <param name="rank">Rank, or dimensionality, of the dataspace.</param>
        /// <param name="current_size">Array containing current size of
        /// dataspace.</param>
        /// <param name="maximum_size">Array containing maximum size of
        /// dataspace.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A supplied dimension array contains fewer entries than the rank.</exception>
        public static herr_t set_extent_simple
            (hid_t space_id, int rank, hsize_t[] current_size, hsize_t[]? maximum_size)
        {
            if (current_size != null && current_size.Length < rank) throw new ArgumentException("Supply one dimension per axis.", nameof(current_size));
            if (maximum_size != null && maximum_size.Length < rank) throw new ArgumentException("Supply one maximum dimension per axis.", nameof(maximum_size));

            fixed (hsize_t* currentPtr = current_size, maxPtr = maximum_size)
            {
                return set_extent_simple_native(space_id, rank, currentPtr, maxPtr);
            }
        }

        /// <summary>Imports simple dataspace extent updates using dimension pointers.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Sset_extent_simple"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t set_extent_simple_native(hid_t space_id, int rank, hsize_t* current_size, hsize_t* maximum_size);
    }
}
