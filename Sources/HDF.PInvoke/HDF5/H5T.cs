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
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using htri_t = System.Int32;
using size_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 datatype operations and predefined datatype identifiers.
    /// </summary>
    public unsafe sealed partial class H5T
    {
        /// <summary>Creates a stateless H5T instance for compatibility. Call the API directly through <see cref="H5T"/>.</summary>
        public H5T() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5T()
        {
            H5.open();
        }

        /// <summary>
        /// These are the various classes of datatypes.
        /// </summary>
        public enum class_t
        {
            /// <summary>
            /// error.
            /// </summary>
            NO_CLASS = -1,

            /// <summary>
            /// integer types.
            /// </summary>
            INTEGER = 0,

            /// <summary>
            /// floating-point types.
            /// </summary>
            FLOAT = 1,

            /// <summary>
            /// date and time types.
            /// </summary>
            TIME = 2,

            /// <summary>
            /// character string types.
            /// </summary>
            STRING = 3,

            /// <summary>
            /// bit field types.
            /// </summary>
            BITFIELD = 4,

            /// <summary>
            /// opaque types.
            /// </summary>
            OPAQUE = 5,

            /// <summary>
            /// compound types.
            /// </summary>
            COMPOUND = 6,

            /// <summary>
            /// reference types.
            /// </summary>
            REFERENCE = 7,

            /// <summary>
            /// enumeration types.
            /// </summary>
            ENUM = 8,

            /// <summary>
            /// variable-Length types.
            /// </summary>
            VLEN = 9,

            /// <summary>
            /// array types.
            /// </summary>
            ARRAY = 10,

            /// <summary>
            /// Complex values composed of two floating-point components.
            /// </summary>
            COMPLEX = 11,

            /// <summary>Number of native datatype classes.</summary>
            NCLASSES = 12
        }

        /// <summary>
        /// Byte orders
        /// </summary>
        public enum order_t
        {
            /// <summary>
            /// error
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// little endian
            /// </summary>
            LE = 0,

            /// <summary>
            /// big endian
            /// </summary>
            BE = 1,

            /// <summary>
            /// VAX mixed endian
            /// </summary>
            VAX = 2,

            /// <summary>
            /// Compound type with mixed member orders
            /// </summary>
            MIXED = 3,

            /// <summary>
            /// no particular order (strings, bits,..)
            /// </summary>
            NONE = 4,

            /// <summary>
            /// Misspelled alias of <see cref="NONE"/>.
            /// </summary>
            [Obsolete("Use NONE.")]
            ONE = NONE
        }

        /// <summary>
        /// Types of integer sign schemes
        /// </summary>
        public enum sign_t
        {
            /// <summary>
            /// error
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// unsigned
            /// </summary>
            NONE = 0,

            /// <summary>
            /// two's complement
            /// </summary>
            SGN_2 = 1,

            /// <summary>
            /// sentinel: this must be last!.
            /// </summary>
            NSGN = 2
        }

        /// <summary>
        /// Floating-point normalization schemes
        /// </summary>
        public enum norm_t
        {
            /// <summary>
            /// error
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// msb of mantissa isn't stored, always 1
            /// </summary>
            IMPLIED = 0,

            /// <summary>
            /// msb of mantissa is always 1
            /// </summary>
            MSBSET = 1,

            /// <summary>
            /// not normalized
            /// </summary>
            NONE = 2
        }

        /// <summary>
        /// Character set to use for text strings.
        /// </summary>
        public enum cset_t
        {
            /// <summary>
            /// error [value = -1].
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// US ASCII [value = 0].
            /// </summary>
            ASCII = 0,

            /// <summary>
            /// UTF-8 Unicode encoding [value = 1].
            /// </summary>
            UTF8 = 1,

            // reserved for later use [values = 2-15]
            /// <summary>
            /// reserved for later use.
            /// </summary>
            [System.ComponentModel.Browsable(false)]
            [System.ComponentModel.EditorBrowsable(
                System.ComponentModel.EditorBrowsableState.Never)]
            RESERVED_2 = 2,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_3 = 3,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_4 = 4,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_5 = 5,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_6 = 6,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_7 = 7,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_8 = 8,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_9 = 9,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_10 = 10,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_11 = 11,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_12 = 12,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_13 = 13,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_14 = 14,

            /// <summary>
            /// reserved for later use.
            /// </summary>
            RESERVED_15 = 15
        }

        /// <summary>
        /// Number of character sets actually defined
        /// </summary>
        public const cset_t NCSET = cset_t.RESERVED_2;

        /// <summary>
        /// Type of padding to use in character strings.
        /// </summary>
        public enum str_t
        {
            /// <summary>
            /// error
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// null terminate like in C
            /// </summary>
            NULLTERM = 0,

            /// <summary>
            /// pad with nulls
            /// </summary>
            NULLPAD = 1,

            /// <summary>
            /// pad with spaces like in Fortran
            /// </summary>
            SPACEPAD = 2,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_3 = 3,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_4 = 4,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_5 = 5,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_6 = 6,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_7 = 7,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_8 = 8,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_9 = 9,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_10 = 10,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_11 = 11,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_12 = 12,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_13 = 13,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_14 = 14,

            /// <summary>
            /// reserved for later use
            /// </summary>
            RESERVED_15 = 15
        }

        /// <summary>
        /// num H5T_str_t types actually defined
        /// </summary>
        public const str_t H5T_NSTR = str_t.RESERVED_3;

        /// <summary>
        /// Type of padding to use in other atomic types
        /// </summary>
        public enum pad_t
        {
            /// <summary>
            /// error
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// always set to zero
            /// </summary>
            ZERO = 0,

            /// <summary>
            /// always set to one
            /// </summary>
            ONE = 1,

            /// <summary>
            /// set to background value
            /// </summary>
            BACKGROUND = 2,

            /// <summary>
            /// sentinel: THIS MUST BE LAST.
            /// </summary>
            NPAD = 3
        }

        /// <summary>
        /// The exception type passed into the conversion callback function
        /// </summary>
        public enum conv_except_t
        {
            /// <summary>
            /// source value is greater than destination's range
            /// </summary>
            RANGE_HI = 0,

            /// <summary>
            /// source value is less than destination's range
            /// </summary>
            RANGE_LOW = 1,

            /// <summary>
            /// source value loses precision in destination
            /// </summary>
            PRECISION = 2,

            /// <summary>
            /// source value is truncated in destination
            /// </summary>
            TRUNCATE = 3,

            /// <summary>
            /// source value is positive infinity(floating number)
            /// </summary>
            PINF = 4,

            /// <summary>
            /// source value is negative infinity(floating number)
            /// </summary>
            NINF = 5,

            /// <summary>
            /// source value is NaN(floating number)
            /// </summary>
            NAN = 6
        }

        /// <summary>
        /// Commands sent to conversion functions
        /// </summary>
        public enum cmd_t
        {
            /// <summary>
            /// query and/or initialize private data
            /// </summary>
            INIT = 0,

            /// <summary>
            /// convert data from source to dest datatype
            /// </summary>
            CONV = 1,

            /// <summary>
            /// function is being removed from path
            /// </summary>
            FREE = 2
        }

        /// <summary>
        /// How is the `bkg' buffer used by the conversion function?
        /// </summary>
        public enum bkg_t
        {
            /// <summary>
            /// background buffer is not needed, send NULL
            /// </summary>
            NO = 0,

            /// <summary>
            /// bkg buffer used as temp storage only
            /// </summary>
            TEMP = 1,

            /// <summary>
            /// init bkg buf with data before conversion
            /// </summary>
            YES = 2
        }

        /// <summary>
        /// Type conversion client data
        /// </summary>
        public struct cdata_t
        {
            /// <summary>
            /// what should the conversion function do?
            /// </summary>
            public cmd_t command;

            /// <summary>
            /// is the background buffer needed?
            /// </summary>
            public bkg_t need_bkg;

            /// <summary>
            /// recalculate private data
            /// </summary>
            public hbool_t recalc;

            /// <summary>
            /// private data
            /// </summary>
            public IntPtr priv;
        }

        /// <summary>
        /// Conversion function persistence
        /// </summary>
        public enum pers_t
        {
            /// <summary>
            /// wild card
            /// </summary>
            DONTCARE = -1,

            /// <summary>
            /// hard conversion function
            /// </summary>
            HARD = 0,

            /// <summary>
            /// soft conversion function
            /// </summary>
            SOFT = 1
        }

        /// <summary>
        /// The order to retrieve atomic native datatype
        /// </summary>
        public enum direction_t
        {
            /// <summary>
            /// default direction is ascending
            /// </summary>
            DEFAULT = 0,

            /// <summary>
            /// in ascending order
            /// </summary>
            ASCEND = 1,

            /// <summary>
            /// in descending order
            /// </summary>
            DESCEND = 2
        }

        /// <summary>
        /// The return value from conversion callback function
        /// conv_except_func_t
        /// </summary>
        public enum conv_ret_t
        {
            /// <summary>
            /// abort conversion [value = -1]
            /// </summary>
            ABORT = -1,

            /// <summary>
            /// callback function failed to handle the exception [value = 0]
            /// </summary>
            UNHANDLED = 0,

            /// <summary>
            /// callback function handled the exception successfully [value = 1]
            /// </summary>
            HANDLED = 1
        }

        /// <summary>
        /// Variable Length Datatype struct in memory
        /// (This is only used for VL sequences, not VL strings, which are
        /// stored in byte[]'s)
        /// </summary>
        public struct hvl_t
        {
            /// <summary>
            /// Length of VL data (in base type units)
            /// </summary>
            public size_t len;

            /// <summary>
            /// Pointer to VL data
            /// </summary>
            public IntPtr p;
        }

        /// <summary>
        /// Indicate that a string is variable length (null-terminated in C,
        /// instead of fixed length)
        /// </summary>
        public static readonly IntPtr VARIABLE = new IntPtr(-1);

        /// <summary>
        /// Maximum length of an opaque tag
        /// </summary>
        public const int OPAQUE_TAG_MAX = 256;

        /// <summary>
        /// Exception handler.  If an exception like overflow happenes during
        /// conversion, this function is called if it's registered through
        /// H5P.set_type_conv_cb.
        /// </summary>
        /// <param name="except_type">The datatype conversion exception being reported.</param>
        /// <param name="src_id">The source datatype identifier.</param>
        /// <param name="dst_id">The destination datatype identifier.</param>
        /// <param name="src_buf">The source value buffer.</param>
        /// <param name="dst_buf">The destination value buffer, which the callback may fill when handling the exception.</param>
        /// <param name="user_data">The caller-provided callback state.</param>
        /// <returns>HANDLED if the callback supplied the result, UNHANDLED to use the default conversion, or ABORT to fail the conversion.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate conv_ret_t conv_except_func_t
        (conv_except_t except_type, hid_t src_id, hid_t dst_id,
        IntPtr src_buf, IntPtr dst_buf, IntPtr user_data);

        /// <summary>
        /// Converts elements between native HDF5 datatype representations.
        /// </summary>
        /// <param name="src_id">The source datatype identifier.</param>
        /// <param name="dst_id">The destination datatype identifier.</param>
        /// <param name="cdata">Borrowed pointer to the native <see cref="cdata_t"/> conversion state and command information.</param>
        /// <param name="nelmts">The number of elements to convert.</param>
        /// <param name="buf_stride">The byte stride between elements in the conversion buffer.</param>
        /// <param name="bkg_stride">The byte stride between elements in the background buffer.</param>
        /// <param name="buf">The data buffer supplied to the native operation.</param>
        /// <param name="bkg">The background buffer used to preserve destination values during conversion.</param>
        /// <param name="dset_xfer_plist">The dataset-transfer property-list identifier used for the conversion.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t conv_t
        (hid_t src_id, hid_t dst_id, IntPtr cdata,
        size_t nelmts, size_t buf_stride, size_t bkg_stride, IntPtr buf,
        IntPtr bkg, hid_t dset_xfer_plist = H5P.DEFAULT);

        /// <summary>
        /// Creates an array datatype object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="base_type_id">Datatype identifier for the array base
        /// datatype.</param>
        /// <param name="rank">Rank of the array.</param>
        /// <param name="dims">Size of each array dimension.</param>
        /// <returns>Returns a valid datatype identifier if successful;
        /// otherwise returns a negative value.</returns>
        public static hid_t array_create
            (hid_t base_type_id, uint rank, hsize_t[] dims)
        {
            BufferCapacity.Require(dims?.Length ?? 0, rank, nameof(dims));

            fixed (hsize_t* dimsPtr = dims)
            {
                return array_create_native(base_type_id, rank, dimsPtr);
            }
        }

        /// <summary>Imports array datatype creation using a dimension pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tarray_create2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial hid_t array_create_native(hid_t base_type_id, uint rank, hsize_t* dims);

        /// <summary>
        /// Releases a datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gafcba4db244f6a4d71e99c6e72b8678f0
        /// </summary>
        /// <param name="type_id">Identifier of datatype to release.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t type_id);

        /// <summary>
        /// Commits a transient datatype, linking it into the file and creating
        /// a new named datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga10352b6fa9ac58a7fbd5299496f1df31
        /// </summary>
        /// <param name="loc_id">Location identifier</param>
        /// <param name="name">Name given to committed datatype</param>
        /// <param name="dtype_id">Identifier of datatype to be committed and,
        /// upon function’s return, identifier for the committed datatype</param>
        /// <param name="lcpl_id">Link creation property list</param>
        /// <param name="tcpl_id">Datatype creation property list</param>
        /// <param name="tapl_id">Datatype access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcommit2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t commit
            (hid_t loc_id, byte[] name, hid_t dtype_id, hid_t lcpl_id = H5P.DEFAULT, hid_t tcpl_id = H5P.DEFAULT, hid_t tapl_id = H5P.DEFAULT);

        /// <summary>
        /// Commits a transient datatype, linking it into the file and creating
        /// a new named datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga10352b6fa9ac58a7fbd5299496f1df31
        /// </summary>
        /// <param name="loc_id">Location identifier</param>
        /// <param name="name">Name given to committed datatype</param>
        /// <param name="dtype_id">Identifier of datatype to be committed and,
        /// upon function’s return, identifier for the committed datatype</param>
        /// <param name="lcpl_id">Link creation property list</param>
        /// <param name="tcpl_id">Datatype creation property list</param>
        /// <param name="tapl_id">Datatype access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcommit2", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t commit
            (hid_t loc_id, string name, hid_t dtype_id, hid_t lcpl_id = H5P.DEFAULT, hid_t tcpl_id = H5P.DEFAULT, hid_t tapl_id = H5P.DEFAULT);

        /// <summary>
        /// Commits a transient datatype to a file, creating a new named
        /// datatype, but does not link it into the file structure.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga510d2e4ab51247ab1a915be701001581
        /// </summary>
        /// <param name="loc_id">A file or group identifier specifying the file
        /// in which the new named datatype is to be created.</param>
        /// <param name="dtype_id">A datatype identifier.</param>
        /// <param name="tcpl_id">A datatype creation property list identifier.</param>
        /// <param name="tapl_id">A datatype access property list identifier.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcommit_anon"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t commit_anon
            (hid_t loc_id, hid_t dtype_id, hid_t tcpl_id = H5P.DEFAULT, hid_t tapl_id = H5P.DEFAULT);

        /// <summary>
        /// Determines whether a datatype is a named type or a transient type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga0eba38d8c49784269e71ac9fa79b0f0a
        /// </summary>
        /// <param name="dtype_id">Datatype identifier.</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, if the datatype has been committed, or 0 (zero),
        /// for <code>FALSE</code>, if the datatype has not been committed.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcommitted"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t committed(hid_t dtype_id);

        /// <summary>
        /// Check whether the library’s default conversion is hard conversion.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="src_id">Identifier for the source datatype.</param>
        /// <param name="dst_id">Identifier for the destination datatype.</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, if the datatype has been committed, or 0 (zero),
        /// for <code>FALSE</code>, if the datatype has not been committed.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcompiler_conv"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t compiler_conv(hid_t src_id, hid_t dst_id);

        /// <summary>
        /// Converts data from one specified datatype to another.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="src_type_id">Identifier for the source datatype.</param>
        /// <param name="dest_type_id">Identifier for the destination datatype.</param>
        /// <param name="nelmts">Size of array <paramref name="buf"/>.</param>
        /// <param name="buf">Array containing pre- and post-conversion values.</param>
        /// <param name="background">Optional background buffer.</param>
        /// <param name="plist_id">Dataset transfer property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tconvert"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t convert
            (hid_t src_type_id, hid_t dest_type_id, size_t nelmts, IntPtr buf, IntPtr background, hid_t plist_id = H5P.DEFAULT);

        /// <summary>
        /// Copies an existing datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gaec07efbab84f4e5b4ed22f010786be8e
        /// </summary>
        /// <param name="type_id">Identifier of datatype to copy.</param>
        /// <returns>Returns a datatype identifier if successful; otherwise
        /// returns a negative value</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcopy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t copy(hid_t type_id);

        /// <summary>
        /// Creates a new datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gaa9afc38e1a7d35e4d0bec24c569b3c65
        /// </summary>
        /// <param name="cls">Class of datatype to create.</param>
        /// <param name="size">Size, in bytes, of the datatype being created</param>
        /// <returns>Returns datatype identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tcreate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create(class_t cls, size_t size);

        /// <summary>
        /// Decode a binary object description of datatype and return a new
        /// object handle.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="buf">Buffer for the datatype object to be decoded.</param>
        /// <returns>Returns an object identifier (non-negative) if successful;
        /// otherwise returns a negative value.</returns>
        public static hid_t decode(byte[] buf)
        {
            if (buf == null || buf.Length == 0)
            {
                return -1;
            }

            fixed (byte* ptr = buf)
            {
                return decode2((IntPtr)ptr, (UIntPtr)buf.Length);
            }
        }

        /// <summary>
        /// Determines whether a datatype contains any datatypes of the given
        /// datatype class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gaf0bffa3c338853565f24f29c0f090692
        /// </summary>
        /// <param name="dtype_id">Datatype identifier.</param>
        /// <param name="dtype_class">Datatype class.</param>
        /// <returns>Returns <code>TRUE</code> or <code>FALSE</code> if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tdetect_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t detect_class
            (hid_t dtype_id, class_t dtype_class);

        /// <summary>
        /// Encode a datatype object description into a binary buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga1ceda41ee462fab8dd70bdf67205ed1c
        /// </summary>
        /// <param name="obj_id">Identifier of the object to be encoded.</param>
        /// <param name="buf">Buffer for the object to be encoded into. If the
        /// provided buffer is <code>NULL</code>, only the size of buffer
        /// needed is returned through <paramref name="nalloc"/>.</param>
        /// <param name="nalloc">The size of the buffer allocated or needed.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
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

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tencode"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t encode_native
            (hid_t obj_id, byte* buf, ref size_t nalloc);

        /// <summary>
        /// Creates a new enumeration datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the base datatype.
        /// Must be an integer datatype.</param>
        /// <returns>Returns the datatype identifier for the new enumeration
        /// datatype if successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tenum_create"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t enum_create(hid_t dtype_id);

        /// <summary>
        /// Inserts a new enumeration datatype member.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the enumeration
        /// datatype.</param>
        /// <param name="name">Name of the new member.</param>
        /// <param name="value">Pointer to the value of the new member.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tenum_insert", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t enum_insert
            (hid_t dtype_id, string name, IntPtr value);

        /// <summary>
        /// Returns the symbol name corresponding to a specified member of an
        /// enumeration datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Enumeration datatype identifier.</param>
        /// <param name="value">Value of the enumeration datatype.</param>
        /// <param name="name">Buffer for output of the symbol name.</param>
        /// <param name="size">The capacity of the buffer, in bytes
        /// (characters).</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static herr_t enum_nameof(hid_t dtype_id, IntPtr value, StringBuilder name, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = enum_nameof_utf8(dtype_id, value, buffer, size);

                    if (result >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Tenum_nameof</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tenum_nameof"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t enum_nameof_utf8(hid_t dtype_id, IntPtr value, byte* buffer, size_t size);

        /// <summary>
        /// Returns the value corresponding to a specified member of an
        /// enumeration datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Enumeration datatype identifier.</param>
        /// <param name="name">Symbol name of the enumeration datatype.</param>
        /// <param name="value">Buffer for output of the value of the
        /// enumeration datatype.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tenum_valueof", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t enum_valueof
            (hid_t dtype_id, string name, IntPtr value);

        /// <summary>
        /// Determines whether two datatype identifiers refer to the same
        /// datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gaa92250f289b557b63cba974defa20b0f
        /// </summary>
        /// <param name="type_id1">Identifier of datatype to compare.</param>
        /// <param name="type_id2">Identifier of datatype to compare.</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, if the datatype has been committed, or 0 (zero),
        /// for <code>FALSE</code>, if the datatype has not been committed.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tequal"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t equal(hid_t type_id1, hid_t type_id2);

        /// <summary>
        /// Finds a conversion function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="src_id">Identifier for the source datatype.</param>
        /// <param name="dst_id">Identifier for the destination datatype.</param>
        /// <param name="pcdata">Receives a native-owned pointer to conversion data. Do not free it; its lifetime is controlled by HDF5.</param>
        /// <returns>Returns a pointer to a suitable conversion function if
        /// successful. Otherwise returns <code>NULL</code>.</returns>
        /// <remarks>Use H5T.convert to perform conversions. HDF5 can return an internal converter with a different signature from an application converter.</remarks>
        public static conv_t? find(hid_t src_id, hid_t dst_id, out IntPtr pcdata)
        {
            pcdata = default;

            return find_native(src_id, dst_id, ref pcdata);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tfind"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial conv_t? find_native(hid_t src_id, hid_t dst_id, ref IntPtr pcdata);

        /// <summary>
        /// Flushes all buffers associated with a committed datatype to disk.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gafd60389b49e1e5e6f37caffbe6cbf6e5
        /// </summary>
        /// <param name="type_id">Identifier of the committed datatype to be
        /// flushed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tflush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t flush(hid_t type_id);

        /// <summary>
        /// Retrieves sizes of array dimensions.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="adtype_id">Array datatype identifier.</param>
        /// <param name="dims">Sizes of array dimensions.</param>
        /// <returns>Returns the non-negative number of dimensions of the array
        /// type if successful; otherwise returns a negative value.</returns>
        public static int get_array_dims
            (hid_t adtype_id, hsize_t[]? dims)
        {
            var rank = get_array_ndims(adtype_id);
            if (rank < 0)
            {
                return -1;
            }

            BufferCapacity.Require(dims?.Length ?? 0, (ulong)rank, nameof(dims), optional: true);

            fixed (hsize_t* dimsPtr = dims)
            {
                return get_array_dims_native(adtype_id, dimsPtr);
            }
        }

        /// <summary>Imports array datatype dimension retrieval using a dimension pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_array_dims2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial int get_array_dims_native(hid_t adtype_id, hsize_t* dims);

        /// <summary>
        /// Returns the rank of an array datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="adtype_id">Array datatype identifier.</param>
        /// <returns>Returns the rank of the array if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_array_ndims"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_array_ndims(hid_t adtype_id);

        /// <summary>
        /// Returns the datatype class identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga364545c053f925fec65880b235e37898
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns datatype class identifier if successful; otherwise
        /// <code>H5T_NO_CLASS</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial class_t get_class(hid_t dtype_id);

        /// <summary>
        /// Returns a copy of a datatype creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga6802c22c6e90216aa839a4a83909a54c
        /// </summary>
        /// <param name="dtype_id">Datatype identifier.</param>
        /// <returns>Returns a datatype property list identifier if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_create_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_create_plist(hid_t dtype_id);

        /// <summary>
        /// Retrieves the character set type of a string datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns a valid character set type if successful;
        /// otherwise <code>H5T.cset_t.CSET_ERROR</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_cset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial cset_t get_cset(hid_t dtype_id);

        /// <summary>
        /// Retrieves the exponent bias of a floating-point type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns the bias if successful; otherwise 0.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_ebias"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial size_t get_ebias(hid_t dtype_id);

        /// <summary>
        /// Retrieves floating point datatype bit field information.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <param name="spos">Pointer to location to return floating-point
        /// sign bit.</param>
        /// <param name="epos">Pointer to location to return exponent
        /// bit-position.</param>
        /// <param name="esize">Pointer to location to return size of exponent
        /// in bits.</param>
        /// <param name="mpos">Pointer to location to return mantissa
        /// bit-position.</param>
        /// <param name="msize">Pointer to location to return size of mantissa
        /// in bits.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_fields"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_fields
            (hid_t dtype_id, ref size_t spos, ref size_t epos, ref size_t esize, ref size_t mpos, ref size_t msize);

        /// <summary>
        /// Retrieves the internal padding type for unused bits in
        /// floating-point datatypes.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns a valid padding type if successful; otherwise
        /// <code>H5T.pad_t.ERROR</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_inpad"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial pad_t get_inpad(hid_t dtype_id);

        /// <summary>
        /// Returns datatype class of compound datatype member.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="cdtype_id">Datatype identifier of compound object.</param>
        /// <param name="member_no">Compound type member number.</param>
        /// <returns>Returns the datatype class, a non-negative value, if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_member_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial class_t get_member_class
            (hid_t cdtype_id, uint member_no);

        /// <summary>
        /// Retrieves the index of a compound or enumeration datatype member.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <param name="field_name">Name of the field or member whose index is
        /// to be retrieved.</param>
        /// <returns>Returns a valid field or member index if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_member_index", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_member_index
            (hid_t dtype_id, string field_name);

        /// <summary>
        /// Retrieves the name of a compound or enumeration datatype member.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <param name="field_idx">Zero-based index of the field or element
        /// whose name is to be retrieved.</param>
        /// <returns>Returns a pointer to a string allocated in unmanaged
        /// memory if successful; otherwise returns <code>NULL</code>.</returns>
        /// <remarks>The caller is responsible for freeing the allocated
        /// memory.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_member_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr get_member_name
            (hid_t dtype_id, uint field_idx);

        /// <summary>
        /// Retrieves the offset of a field of a compound datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <param name="memb_no">Number of the field whose offset is
        /// requested.</param>
        /// <returns>The member offset in bytes; zero may indicate either the first member or an error.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_member_offset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial size_t get_member_offset
            (hid_t dtype_id, uint memb_no);

        /// <summary>
        /// Returns the datatype of the specified member.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <param name="field_idx">Field index (0-based) of the field type to
        /// retrieve.</param>
        /// <returns>Returns the identifier of a copy of the datatype of the
        /// field if successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_member_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_member_type
            (hid_t dtype_id, uint field_idx);

        /// <summary>
        /// Returns the value of an enumeration datatype member.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the enumeration
        /// datatype.</param>
        /// <param name="memb_no">Number of the enumeration datatype member.</param>
        /// <param name="value">Pointer to a buffer for output of the value of
        /// the enumeration datatype member.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_member_value"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_member_value
            (hid_t dtype_id, uint memb_no, IntPtr value);

        /// <summary>
        /// Returns the native datatype of a specified datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga05b99133058637e8daa5d745381ddd3d
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the dataset
        /// datatype.</param>
        /// <param name="direction">Direction of search.</param>
        /// <returns>Returns the native datatype identifier for the specified
        /// dataset datatype if successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_native_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_native_type
            (hid_t dtype_id, direction_t direction);

        /// <summary>
        /// Retrieves the number of elements in a compound or enumeration
        /// datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns the number of elements if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_nmembers"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_nmembers(hid_t dtype_id);

        /// <summary>
        /// Retrieves mantissa normalization of a floating-point datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns a valid normalization type if successful;
        /// otherwise <code>H5T.norm_t.ERROR</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_norm"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial norm_t get_norm(hid_t dtype_id);

        /// <summary>
        /// Retrieves the bit offset of the first significant bit.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns an offset value if successful; otherwise returns a
        /// negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_offset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_offset(hid_t dtype_id);

        /// <summary>
        /// Returns the byte order of an atomic datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns a byte order constant if successful; otherwise
        /// <code>H5T.order_t.ERROR</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_order"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial order_t get_order(hid_t dtype_id);

        /// <summary>
        /// Retrieves the padding type of the least and most-significant bit
        /// padding.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <param name="lsb">Pointer to location to return least-significant
        /// bit padding type.</param>
        /// <param name="msb">Pointer to location to return most-significant
        /// bit padding type.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_pad"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_pad
            (hid_t dtype_id, ref pad_t lsb, ref pad_t msb);

        /// <summary>
        /// Returns the precision of an atomic datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns the number of significant bits if successful;
        /// otherwise 0.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_precision"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial size_t get_precision(hid_t dtype_id);

        /// <summary>
        /// Retrieves the sign type for an integer type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns a valid sign type if successful; otherwise
        /// <code>H5T.sign_t.ERROR</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_sign"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial sign_t get_sign(hid_t dtype_id);

        /// <summary>
        /// Returns the size of a datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga1b971589cd7a86f3e84affdee455564e
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns the size of the datatype in bytes if successful;
        /// otherwise 0.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial size_t get_size(hid_t dtype_id);

        /// <summary>
        /// Retrieves the type of padding used for a string datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to query.</param>
        /// <returns>Returns a valid string storage mechanism if successful;
        /// otherwise <code>H5T.str_t.ERROR</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_strpad"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial str_t get_strpad(hid_t dtype_id);

        /// <summary>
        /// Returns the base datatype from which a datatype is derived.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga331e8f7b388a50af77294018db788de3
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the derived
        /// datatype.</param>
        /// <returns>Returns the datatype identifier for the base datatype if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_super"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_super(hid_t dtype_id);

        /// <summary>
        /// Gets the tag associated with an opaque datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the opaque datatype.</param>
        /// <returns>Returns a pointer to a string allocated in unmanaged
        /// memory if successful; otherwise returns <code>NULL</code>.</returns>
        /// <remarks>The caller is responsible for freeing the allocated
        /// memory.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tget_tag"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr get_tag(hid_t dtype_id);

        /// <summary>
        /// Adds a new member to a compound datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of compound datatype to modify.</param>
        /// <param name="name">Name of the field to insert.</param>
        /// <param name="offset">Offset in memory structure of the field to
        /// insert.</param>
        /// <param name="field_id">Datatype identifier of the field to insert.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tinsert", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t insert
            (hid_t dtype_id, string name, size_t offset, hid_t field_id);

        /// <summary>
        /// Determines whether datatype is a variable-length string.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Datatype identifier.</param>
        /// <returns>Returns <code>TRUE</code> or <code>FALSE</code> if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tis_variable_str"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t is_variable_str(hid_t dtype_id);

        /// <summary>
        /// Locks a datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga523642dbf4c60a83127fff87664a965b
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to lock.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tlock"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t lock_datatype(hid_t dtype_id);

        /// <summary>
        /// Opens a committed (named) datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga7e65e77634f1fb4ba38cbcdab9a59bc2
        /// </summary>
        /// <param name="loc_id">A file or group identifier.</param>
        /// <param name="name">A datatype name, defined within the file or
        /// group identified by <paramref name="loc_id"/>.</param>
        /// <param name="tapl_id">Datatype access property list identifier.</param>
        /// <returns>Returns a committed datatype identifier if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Topen2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t loc_id, byte[] name, hid_t tapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens a committed (named) datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga7e65e77634f1fb4ba38cbcdab9a59bc2
        /// </summary>
        /// <param name="loc_id">A file or group identifier.</param>
        /// <param name="name">A datatype name, defined within the file or
        /// group identified by <paramref name="loc_id"/>.</param>
        /// <param name="tapl_id">Datatype access property list identifier.</param>
        /// <returns>Returns a committed datatype identifier if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Topen2", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t loc_id, string name, hid_t tapl_id = H5P.DEFAULT);

        /// <summary>
        /// Recursively removes padding from within a compound datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to modify.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tpack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t pack(hid_t dtype_id);

        /// <summary>
        /// Refreshes all buffers associated with a committed datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#ga5bc56f6b85e114829dc12d6b18d66f4d
        /// </summary>
        /// <param name="type_id">Identifier of the committed datatype to be
        /// refreshed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Trefresh"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t H5Trefresh(hid_t type_id);

        /// <inheritdoc cref="H5Trefresh"/>
        public static herr_t refresh(hid_t type_id) => H5Trefresh(type_id);

        /// <summary>
        /// Registers a conversion function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="type">Conversion function type</param>
        /// <param name="name">Name displayed in diagnostic output</param>
        /// <param name="src_id">Identifier of source datatype</param>
        /// <param name="dst_id">Identifier of destination datatype</param>
        /// <param name="func">Function to convert between source and
        /// destination datatypes</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. The conversion function stays rooted until a successful H5.close, because native HDF5 keeps its address in the conversion path table; it must not throw through native code. Pass the same delegate instance to <see cref="unregister"/>.</remarks>
        public static herr_t register(pers_t type, string name, hid_t src_id, hid_t dst_id, conv_t func)
        {
            CallbackRoots.ValidateLifetime(func);
            var status = register_native(type, name, src_id, dst_id, func);
            if (status >= 0)
            {
                CallbackRoots.Retain(func);
            }

            GC.KeepAlive(func);

            return status;
        }

        /// <summary>Registers the conversion function address; the public forwarder owns its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tregister", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t register_native(pers_t type, string name, hid_t src_id, hid_t dst_id, conv_t func);

        /// <summary>
        /// Sets character set to be used in a string or character datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to modify.</param>
        /// <param name="cset">Character set type.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_cset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_cset(hid_t dtype_id, cset_t cset);

        /// <summary>
        /// Sets the exponent bias of a floating-point type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="ebias">Exponent bias value.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_ebias"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_ebias(hid_t dtype_id, size_t ebias);

        /// <summary>
        /// Sets locations and sizes of floating point bit fields.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="spos">Sign position, i.e., the bit offset of the
        /// floating-point sign bit.</param>
        /// <param name="epos">Exponent bit position.</param>
        /// <param name="esize">Size of exponent in bits.</param>
        /// <param name="mpos">Mantissa bit position.</param>
        /// <param name="msize">Size of mantissa in bits.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_fields"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fields
            (hid_t dtype_id, size_t spos, size_t epos, size_t esize, size_t mpos, size_t msize);

        /// <summary>
        /// Sets interal bit padding of floating point numbers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to modify.</param>
        /// <param name="inpad">Padding type.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_inpad"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_inpad(hid_t dtype_id, pad_t inpad);

        /// <summary>
        /// Sets the mantissa normalization of a floating-point datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="norm">Mantissa normalization type.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_norm"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_norm(hid_t dtype_id, norm_t norm);

        /// <summary>
        /// Sets the bit offset of the first significant bit.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="offset">Offset of first significant bit.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_offset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_offset(hid_t dtype_id, size_t offset);

        /// <summary>
        /// Sets the byte order of a datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="order">Byte order.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_order"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_order(hid_t dtype_id, order_t order);

        /// <summary>
        /// Sets the least and most-significant bits padding types.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="lsb">Padding type for least-significant bits.</param>
        /// <param name="msb">Padding type for most-significant bits.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_pad"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_pad
            (hid_t dtype_id, pad_t lsb, pad_t msb);

        /// <summary>
        /// Sets the precision of an atomic datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="precision">Number of bits of precision for datatype.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_precision"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_precision
            (hid_t dtype_id, size_t precision);

        /// <summary>
        /// Sets the sign property for an integer type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to set.</param>
        /// <param name="sign">Sign type.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_sign"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_sign(hid_t dtype_id, sign_t sign);

        /// <summary>
        /// Sets the total size for a datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html#gae5f38bfd4a4c557496b3194b5180212c
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype for which the size is
        /// being changed</param>
        /// <param name="size">New datatype size in bytes or <code>VARIABLE</code></param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_size(hid_t dtype_id, size_t size);

        /// <summary>
        /// Defines the type of padding used for character strings.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Identifier of datatype to modify.</param>
        /// <param name="strpad">String padding type.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_strpad"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_strpad(hid_t dtype_id, str_t strpad);

        /// <summary>
        /// Tags an opaque datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="dtype_id">Datatype identifier for the opaque datatype
        /// to be tagged.</param>
        /// <param name="tag">Descriptive ASCII string with which the opaque
        /// datatype is to be tagged.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks><paramref name="tag"/> is intended to provide a concise
        /// description; the maximum size is hard-coded in the HDF5 Library as
        /// 256 bytes </remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tset_tag", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_tag(hid_t dtype_id, string tag);

        /// <summary>
        /// Removes a conversion function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="type">Conversion function type</param>
        /// <param name="name">Name displayed in diagnostic output.</param>
        /// <param name="src_id">Identifier of source datatype.</param>
        /// <param name="dst_id">Identifier of destination datatype.</param>
        /// <param name="func">Function to convert between source and
        /// destination datatypes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tunregister", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t unregister
            (pers_t type, string? name, hid_t src_id, hid_t dst_id, conv_t? func);

        /// <summary>
        /// Creates a new variable-length array datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_t.html
        /// </summary>
        /// <param name="base_type_id">Base type of datatype to create.</param>
        /// <returns>Returns datatype identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Tvlen_create"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t vlen_create(hid_t base_type_id);
    }
}
