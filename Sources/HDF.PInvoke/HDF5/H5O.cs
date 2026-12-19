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
using htri_t = System.Int32;
using size_t = System.IntPtr;
using ssize_t = System.IntPtr;
using time_t = System.Int64;
using uint64_t = System.UInt64;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 object inspection, copying, and visitation operations.
    /// </summary>
    public unsafe sealed partial class H5O
    {
        /// <summary>Creates a stateless H5O instance for compatibility. Call the API directly through <see cref="H5O"/>.</summary>
        public H5O() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5O()
        {
            H5.open();
        }

        #region Flags for object copy (H5Ocopy)

        /// <summary>
        /// Copy only immediate members
        /// </summary>
        public const uint COPY_SHALLOW_HIERARCHY_FLAG = 0x0001u;

        /// <summary>
        /// Expand soft links into new objects
        /// </summary>
        public const uint COPY_EXPAND_SOFT_LINK_FLAG = 0x0002u;

        /// <summary>
        /// Expand external links into new objects
        /// </summary>
        public const uint COPY_EXPAND_EXT_LINK_FLAG = 0x0004u;

        /// <summary>
        /// Copy objects that are pointed by references
        /// </summary>
        public const uint COPY_EXPAND_REFERENCE_FLAG = 0x0008u;

        /// <summary>
        /// Copy object without copying attributes
        /// </summary>
        public const uint COPY_WITHOUT_ATTR_FLAG = 0x0010u;

        /// <summary>
        /// Copy <code>NULL</code> messages (empty space)
        /// </summary>
        public const uint COPY_PRESERVE_NULL_FLAG = 0x0020u;

        /// <summary>
        /// Merge committed datatypes in dest file
        /// </summary>
        public const uint COPY_MERGE_COMMITTED_DTYPE_FLAG = 0x0040u;

        /// <summary>
        /// All object copying flags (for internal checking
        /// </summary>
        public const uint COPY_ALL = 0x007Fu;

        #endregion

        #region Flags for shared message indexes
        /* Pass these flags in using the mesg_type_flags parameter in
         * H5P_set_shared_mesg_index.
         * (Developers: These flags correspond to object header message type IDs,
         * but we need to assign each kind of message to a different bit so that
         * one index can hold multiple types.)
         */
        /// <summary>
        /// No shared messages
        /// </summary>
        public const uint SHMESG_NONE_FLAG = 0x0000;

        /// <summary>
        /// Simple Dataspace Message.
        /// </summary>
        public const uint SHMESG_SDSPACE_FLAG = ((uint)1 << 0x0001);

        /// <summary>
        /// Datatype Message.
        /// </summary>
        public const uint SHMESG_DTYPE_FLAG = ((uint)1 << 0x0003);

        /// <summary>
        /// Fill Value Message.
        /// </summary>
        public const uint SHMESG_FILL_FLAG = ((uint)1 << 0x0005);

        /// <summary>
        /// Filter pipeline message.
        /// </summary>
        public const uint SHMESG_PLINE_FLAG = ((uint)1 << 0x000b);

        /// <summary>
        /// Attribute Message.
        /// </summary>
        public const uint SHMESG_ATTR_FLAG = ((uint)1 << 0x000c);

        /// <summary>
        /// Combines the supported shared object-header message-type flags.
        /// </summary>
        public const uint SHMESG_ALL_FLAG = (SHMESG_SDSPACE_FLAG |
            SHMESG_DTYPE_FLAG | SHMESG_FILL_FLAG | SHMESG_PLINE_FLAG |
            SHMESG_ATTR_FLAG);

        #endregion

        #region Object header status flag definitions

        /// <summary>
        /// 2-bit field indicating # of bytes to store the size of chunk 0's
        /// data
        /// </summary>
        public const uint HDR_CHUNK0_SIZE = 0x03;

        /// <summary>
        /// Attribute creation order is tracked
        /// </summary>
        public const uint HDR_ATTR_CRT_ORDER_TRACKED = 0x04;

        /// <summary>
        /// Attribute creation order has index
        /// </summary>
        public const uint HDR_ATTR_CRT_ORDER_INDEXED = 0x08;

        /// <summary>
        /// Non-default attribute storage phase change values stored
        /// </summary>
        public const uint HDR_ATTR_STORE_PHASE_CHANGE = 0x10;

        /// <summary>
        /// Store access, modification, change and birth times for object
        /// </summary>
        public const uint HDR_STORE_TIMES = 0x20;

        /// <summary>
        /// Combines all defined object-header flags.
        /// </summary>
        public const uint HDR_ALL_FLAGS = (HDR_CHUNK0_SIZE |
            HDR_ATTR_CRT_ORDER_TRACKED | HDR_ATTR_CRT_ORDER_INDEXED |
            HDR_ATTR_STORE_PHASE_CHANGE | HDR_STORE_TIMES);

        #endregion

        #region Maximum shared message values.
        /* Number of indexes is 8 to allow room to add new types of messages. */

        /// <summary>
        /// The maximum number of shared-message indexes in a file.
        /// </summary>
        public const uint SHMESG_MAX_NINDEXES = 8;

        /// <summary>
        /// The maximum number of shared messages stored in a list-based index.
        /// </summary>
        public const uint SHMESG_MAX_LIST_SIZE = 5000;

        #endregion

        /// <summary>
        /// Types of objects in file
        /// </summary>
        public enum type_t
        {
            /// <summary>
            /// Unknown object type [value = -1]
            /// </summary>
            UNKNOWN = -1,

            /// <summary>
            /// Object is a group [value = 0]
            /// </summary>
            GROUP,

            /// <summary>
            /// Object is a dataset [value = 1]
            /// </summary>
            DATASET,

            /// <summary>
            /// Object is a named data type [value = 2]
            /// </summary>
            NAMED_DATATYPE,

            /// <summary>
            /// Object is a map provided by a map-capable connector [value = 3].
            /// </summary>
            MAP = 3,

            /// <summary>Number of native object types.</summary>
            NTYPES = 4
        }

        /// <summary>
        /// Information struct for object header metadata
        /// (for H5Oget_info/H5Oget_info_by_name/H5Oget_info_by_idx)
        /// </summary>
        public struct hdr_info_t
        {
            /// <summary>
            /// Version number of header format in file
            /// </summary>
            public uint version;

            /// <summary>
            /// Number of object header messages
            /// </summary>
            public uint nmesgs;

            /// <summary>
            /// Number of object header chunks
            /// </summary>
            public uint nchunks;

            /// <summary>
            /// Object header status flags
            /// </summary>
            public uint flags;

            /// <summary>
            /// Byte counts for allocated, used, and free object-header space.
            /// </summary>
            public space_t space;

            /// <summary>
            /// Bit masks describing present and shared object-header message types.
            /// </summary>
            public mesg_t mesg;

            /// <summary>
            /// Describes the allocation and use of object-header storage in bytes.
            /// </summary>
            public struct space_t
            {
                /// <summary>
                /// Total space for storing object header in file
                /// </summary>
                public hsize_t total;

                /// <summary>
                /// Space within header for object header metadata information
                /// </summary>
                public hsize_t meta;

                /// <summary>
                /// Space within header for actual message information
                /// </summary>
                public hsize_t mesg;

                /// <summary>
                /// Free space within object header
                /// </summary>
                public hsize_t free;
            };

            /// <summary>
            /// Describes message types present in an object header and those stored as shared messages.
            /// </summary>
            public struct mesg_t
            {
                /// <summary>
                /// Flags to indicate presence of message type in header
                /// </summary>
                public uint64_t present;

                /// <summary>
                /// Flags to indicate message type is shared in header
                /// </summary>
                public uint64_t shared;
            };
        }

        /// <summary>
        /// Describes metadata storage used by the object and its attributes.
        /// </summary>
        public struct meta_size_t
        {
            /// <summary>
            /// v1/v2 B-tree and local/fractal heap for groups, B-tree for
            /// chunked datasets
            /// </summary>
            public H5.ih_info_t obj;

            /// <summary>
            /// v2 B-tree and heap for attributes
            /// </summary>
            public H5.ih_info_t attr;
        }

        /// <summary>
        /// Information struct for object
        /// (for H5Oget_info/H5Oget_info_by_name/H5Oget_info_by_idx)
        /// </summary>
        public struct info_t
        {
            /// <summary>
            /// File number that object is located in
            /// </summary>
            public CULong fileno;

            /// <summary>
            /// Object address in file
            /// </summary>
            public haddr_t addr;

            /// <summary>
            /// Basic object type (group, dataset, etc.)
            /// </summary>
            public type_t type;

            /// <summary>
            /// Reference count of object
            /// </summary>
            public uint rc;

            /// <summary>
            /// Access time
            /// </summary>
            public time_t atime;

            /// <summary>
            /// Modification time
            /// </summary>
            public time_t mtime;

            /// <summary>
            /// Change time
            /// </summary>
            public time_t ctime;

            /// <summary>
            /// Birth time
            /// </summary>
            public time_t btime;

            /// <summary>
            /// # of attributes attached to object
            /// </summary>
            public hsize_t num_attrs;

            /// <summary>
            /// Object header information
            /// </summary>
            public hdr_info_t hdr;

            /// <summary>
            /// Extra metadata storage for object and attributes
            /// </summary>
            public meta_size_t meta_size;
        }

        /// <summary>
        /// Prototype for H5Ovisit/H5Ovisit_by_name() operator
        /// </summary>
        /// <param name="obj">The identifier of the object used as the starting point for traversal.</param>
        /// <param name="name">The object name relative to the traversal starting point.</param>
        /// <param name="info">The native object information supplied to the callback.</param>
        /// <param name="op_data">The caller-provided callback state.</param>
        /// <returns>Zero to continue traversal, a positive value to stop successfully, or a negative value to stop with an error.</returns>
        public delegate herr_t iterate_t
        (hid_t obj, IntPtr name, ref info_t info, IntPtr op_data);

        /// <summary>
        /// Controls whether a committed-datatype search continues, stops, or reports an error.
        /// </summary>
        public enum mcdt_search_ret_t
        {
            /// <summary>
            /// Abort H5Ocopy [value = -1]
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Continue the global search of all committed datatypes in the
            /// destination file [value = 0]
            /// </summary>
            CONT,

            /// <summary>
            /// Stop the search, but continue copying. The committed datatype
            /// will be copied but not merged. [value = 1]
            /// </summary>
            STOP
        }

        /// <summary>
        /// Callback to invoke when completing the search for a matching
        /// committed datatype from the committed dtype list
        /// </summary>
        /// <param name="op_data">Pointer to user-defined input data.</param>
        /// <returns>Returns one of the <code>MCDT_SEARCH_*</code> values.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate mcdt_search_ret_t mcdt_search_cb_t(IntPtr op_data);

        /// <summary>
        /// Determines if an HDF5 object (dataset, group, committed datatype)
        /// has had flushes of metadata entries disabled.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gac3b3b768a1c50be46e63cf5a631b30e3
        /// </summary>
        /// <param name="object_id">Identifier of an object in the cache.</param>
        /// <param name="are_disabled">Flushes enabled/disabled.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oare_mdc_flushes_disabled"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t are_mdc_flushes_disabled
            (hid_t object_id, ref hbool_t are_disabled);

        /// <summary>
        /// Closes an object in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga545ad7c54987013ebd50b40fe9e73c61
        /// </summary>
        /// <param name="object_id">Object identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t
            close
            (hid_t object_id);

        /// <summary>
        /// Copies an object in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaa94449be6f67f499be5ddd3fc44f4225
        /// </summary>
        /// <param name="src_loc_id">Object identifier indicating the location
        /// of the source object to be copied</param>
        /// <param name="src_name">Name of the source object to be copied</param>
        /// <param name="dst_loc_id">Location identifier specifying the
        /// destination</param>
        /// <param name="dst_name">Name to be assigned to the new copy</param>
        /// <param name="ocpypl_id">Object copy property list</param>
        /// <param name="lcpl_id">Link creation property list for the new hard
        /// link</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ocopy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t copy
            (hid_t src_loc_id, byte[] src_name, hid_t dst_loc_id, byte[] dst_name, hid_t ocpypl_id = H5P.DEFAULT, hid_t lcpl_id = H5P.DEFAULT);

        /// <summary>
        /// Copies an object in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaa94449be6f67f499be5ddd3fc44f4225
        /// </summary>
        /// <param name="src_loc_id">Object identifier indicating the location
        /// of the source object to be copied</param>
        /// <param name="src_name">Name of the source object to be copied</param>
        /// <param name="dst_loc_id">Location identifier specifying the
        /// destination</param>
        /// <param name="dst_name">Name to be assigned to the new copy</param>
        /// <param name="ocpypl_id">Object copy property list</param>
        /// <param name="lcpl_id">Link creation property list for the new hard
        /// link</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ocopy", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t copy
            (hid_t src_loc_id, string src_name, hid_t dst_loc_id, string dst_name, hid_t ocpypl_id = H5P.DEFAULT, hid_t lcpl_id = H5P.DEFAULT);

        /// <summary>
        /// Decrements an object's reference count.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga60c20da5e244c28a653d4fa23d316b44
        /// </summary>
        /// <param name="object_id">Object identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>
        /// This function must be used with care! Improper use can lead to
        /// inaccessible data, wasted space in the file, or file corruption.
        /// </remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Odecr_refcount"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t decr_refcount(hid_t object_id);

        /// <summary>
        /// Prevents metadata entries for an HDF5 object from being flushed
        /// from the metadata cache to storage.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga0908be309da1fb4f771c1e264fac22ae
        /// </summary>
        /// <param name="object_id">Identifier of the object that will have
        /// flushes disabled.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Odisable_mdc_flushes"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t disable_mdc_flushes(hid_t object_id);

        /// <summary>
        /// Allow metadata entries for an HDF5 object to be flushed
        /// from the metadata cache to storage.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga21014920bdabf6973e233796d7174156
        /// </summary>
        /// <param name="object_id">Identifier of the object that will have
        /// flushes (re-)enabled.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oenable_mdc_flushes"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t enable_mdc_flushes(hid_t object_id);

        /// <summary>
        /// Determines whether a link resolves to an actual object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gab0fef18d97844c4f83d412c5a22def7b
        /// </summary>
        /// <param name="loc_id">Identifier of the file or group to query.</param>
        /// <param name="name">The name of the link to check.</param>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Returns 1 or 0 if successful; otherwise returns a negative
        /// value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oexists_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exists_by_name
            (hid_t loc_id, byte[] name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Flushes all buffers associated with an HDF5 object to disk.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gad99f35048cba4534b6393214684f090f
        /// </summary>
        /// <param name="obj_id">Identifier of the object to be flushed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oflush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t flush(hid_t obj_id);

        /// <summary>
        /// Determines whether a link resolves to an actual object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gab0fef18d97844c4f83d412c5a22def7b
        /// </summary>
        /// <param name="loc_id">Identifier of the file or group to query.</param>
        /// <param name="name">The name of the link to check.</param>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Returns 1 or 0 if successful; otherwise returns a negative
        /// value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oexists_by_name", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exists_by_name
            (hid_t loc_id, string name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves comment for specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html
        /// </summary>
        /// <param name="obj_id">Identifier for the target object.</param>
        /// <param name="comment">The comment.</param>
        /// <param name="size">Size of the <paramref name="comment"/> buffer.</param>
        /// <returns>Upon success, returns the number of characters in the
        /// comment, not including the <code>NULL</code> terminator, or zero
        /// (0) if the object has no comment. The value returned may be larger
        /// than <code>size</code>. Otherwise returns a negative value.</returns>
        public static ssize_t get_comment(hid_t obj_id, StringBuilder? comment, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(comment, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_comment_utf8(obj_id, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, comment);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Oget_comment</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_comment"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_comment_utf8(hid_t obj_id, byte* buffer, size_t size);

        /// <summary>
        /// Retrieves comment for specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html
        /// </summary>
        /// <param name="loc_id">Identifier of a file, group, dataset, or named
        /// datatype.</param>
        /// <param name="name">Name of the object whose comment is to be
        /// retrieved, specified as a path relative to
        /// <paramref name="loc_id"/>.</param>
        /// <param name="comment">The comment.</param>
        /// <param name="size">Size of the <paramref name="comment"/> buffer.</param>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Upon success, returns the number of characters in the
        /// comment, not including the <code>NULL</code> terminator, or zero
        /// (0) if the object has no comment. The value returned may be larger
        /// than <paramref name="size"/>. Otherwise returns a negative value.</returns>
        public static ssize_t get_comment_by_name(hid_t loc_id, byte[] name, StringBuilder? comment, size_t size,
            hid_t lapl_id = H5P.DEFAULT)
        {
            using (var scratch = Utf8Buffer.Rent(comment, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_comment_by_name_utf8(loc_id, name, buffer, size, lapl_id);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, comment);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Oget_comment_by_name</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_comment_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_comment_by_name_utf8(hid_t loc_id, byte[] name, byte* buffer, size_t size, hid_t lapl_id);

        /// <summary>
        /// Retrieves comment for specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html
        /// </summary>
        /// <param name="loc_id">Identifier of a file, group, dataset, or named
        /// datatype.</param>
        /// <param name="name">Name of the object whose comment is to be
        /// retrieved, specified as a path relative to
        /// <paramref name="loc_id"/>.</param>
        /// <param name="comment">The comment.</param>
        /// <param name="size">Size of the <paramref name="comment"/> buffer.</param>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Upon success, returns the number of characters in the
        /// comment, not including the <code>NULL</code> terminator, or zero
        /// (0) if the object has no comment. The value returned may be larger
        /// than <paramref name="size"/>. Otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static ssize_t get_comment_by_name(hid_t loc_id, string name, StringBuilder? comment, size_t size,
            hid_t lapl_id = H5P.DEFAULT)
        {
            using (var scratch = Utf8Buffer.Rent(comment, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_comment_by_name_utf8(loc_id, name, buffer, size, lapl_id);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, comment);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Oget_comment_by_name</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_comment_by_name", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_comment_by_name_utf8(hid_t loc_id, string name, byte* buffer, size_t size, hid_t lapl_id);

        /// <summary>
        /// Retrieves the metadata for an object specified by an identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaf3751684a6706e3ba49b863406011f80
        /// </summary>
        /// <param name="loc_id">Identifier for object of type specified by
        /// <code>H5O.type_t</code></param>
        /// <param name="oinfo">Buffer in which to return object information</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_info1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info(hid_t loc_id, ref info_t oinfo);

        /// <summary>
        /// Retrieves the metadata for an object, identifying the object by an
        /// index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga7208d2cf198dcfc875603323841bffae
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying location
        /// of group in which object is located</param>
        /// <param name="group_name">Name of group in which object is located</param>
        /// <param name="idx_type">Index or field that determines the order</param>
        /// <param name="order">Order within field or index</param>
        /// <param name="n">Object for which information is to be returned</param>
        /// <param name="oinfo">Buffer in which to return object information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_info_by_idx1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_idx
            (hid_t loc_id, byte[] group_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, ref info_t oinfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves the metadata for an object, identifying the object by an
        /// index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga7208d2cf198dcfc875603323841bffae
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying location
        /// of group in which object is located</param>
        /// <param name="group_name">Name of group in which object is located</param>
        /// <param name="idx_type">Index or field that determines the order</param>
        /// <param name="order">Order within field or index</param>
        /// <param name="n">Object for which information is to be returned</param>
        /// <param name="oinfo">Buffer in which to return object information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_info_by_idx1", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_idx
            (hid_t loc_id, string group_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, ref info_t oinfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves the metadata for an object, identifying the object by
        /// location and relative name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga96ce408ffda805210844246904da2842
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying location
        /// of group in which object is located</param>
        /// <param name="name">Name of object, relative to
        /// <paramref name="loc_id"/></param>
        /// <param name="oinfo">Buffer in which to return object information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_info_by_name1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_name
            (hid_t loc_id, byte[] name, ref info_t oinfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves the metadata for an object, identifying the object by
        /// location and relative name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga96ce408ffda805210844246904da2842
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying location
        /// of group in which object is located</param>
        /// <param name="name">Name of group, relative to
        /// <paramref name="loc_id"/></param>
        /// <param name="oinfo">Buffer in which to return object information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oget_info_by_name1", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_name
            (hid_t loc_id, string name, ref info_t oinfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Increments an object's reference count.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga2086bad6c3cd2a711c306a48c093ff55
        /// </summary>
        /// <param name="object_id">Object identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>This function must be used with care! Improper use can
        /// lead to inaccessible data, wasted space in the file, or file
        /// corruption.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oincr_refcount"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t incr_refcount(hid_t object_id);

        /// <summary>
        /// Creates a hard link to an object in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga2c97dd58e64b67d16325fceb7e02113f
        /// </summary>
        /// <param name="obj_id">Object to be linked.</param>
        /// <param name="new_loc_id">File or group identifier specifying
        /// location at which object is to be linked.</param>
        /// <param name="new_name">Name of link to be created, relative to
        /// <paramref name="new_loc_id"/>.</param>
        /// <param name="lcpl_id">Link creation property list identifier.</param>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Olink"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t link
            (hid_t obj_id, hid_t new_loc_id, byte[] new_name, hid_t lcpl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates a hard link to an object in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga2c97dd58e64b67d16325fceb7e02113f
        /// </summary>
        /// <param name="obj_id">Object to be linked.</param>
        /// <param name="new_loc_id">File or group identifier specifying
        /// location at which object is to be linked.</param>
        /// <param name="new_name">Name of link to be created, relative to
        /// <paramref name="new_loc_id"/>.</param>
        /// <param name="lcpl_id">Link creation property list identifier.</param>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Olink", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t link
            (hid_t obj_id, hid_t new_loc_id, string new_name, hid_t lcpl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an object in an HDF5 file by location identifier and path name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga9f635f58c7ddf17f87c253bfbca08bc1
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="name">Path to the object, relative to
        /// <paramref name="loc_id"/>.</param>
        /// <param name="lapl_id">Access property list identifier for the link
        /// pointing to the object</param>
        /// <returns>Returns an object identifier for the opened object if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oopen"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t loc_id, byte[] name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an object in an HDF5 file by location identifier and path name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga9f635f58c7ddf17f87c253bfbca08bc1
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="name">Path to the object, relative to
        /// <paramref name="loc_id"/>.</param>
        /// <param name="lapl_id">Access property list identifier for the link
        /// pointing to the object</param>
        /// <returns>Returns an object identifier for the opened object if
        /// successful; otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oopen", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t loc_id, string name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an object using its address within an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga137f3823adab4daaaf8fe87b40453fa2
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="addr">Object’s address in the file</param>
        /// <returns>Returns an object identifier for the opened object if
        /// successful; otherwise returns a negative value.</returns>
        /// <remarks>This function must be used with care! Improper use can
        /// lead to inaccessible data, wasted space in the file, or file
        /// corruption.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oopen_by_addr"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_addr(hid_t loc_id, haddr_t addr);

        /// <summary>
        /// Open the n-th object in a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaeb66e5cbb3ca79890fc284a0b06762be
        /// </summary>
        /// <param name="loc_id">A file or group identifier.</param>
        /// <param name="group_name">Name of group, relative to
        /// <paramref name="loc_id"/>, in which object is located</param>
        /// <param name="idx_type">Type of index by which objects are ordered</param>
        /// <param name="order">Order of iteration within index</param>
        /// <param name="n">Object to open</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an object identifier for the opened object if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oopen_by_idx"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_idx
            (hid_t loc_id, byte[] group_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Refreshes all buffers associated with an HDF5 object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaf0318b68be9ab23a92b8a6bee0af9e2f
        /// </summary>
        /// <param name="oid">Identifier of the object to be refreshed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Orefresh"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t refresh(hid_t oid);

        /// <summary>
        /// Open the n-th object in a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaeb66e5cbb3ca79890fc284a0b06762be
        /// </summary>
        /// <param name="loc_id">A file or group identifier.</param>
        /// <param name="group_name">Name of group, relative to
        /// <paramref name="loc_id"/>, in which object is located</param>
        /// <param name="idx_type">Type of index by which objects are ordered</param>
        /// <param name="order">Order of iteration within index</param>
        /// <param name="n">Object to open</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an object identifier for the opened object if
        /// successful; otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Oopen_by_idx", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_idx
            (hid_t loc_id, string group_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Recursively visits all objects accessible from a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#ga6efdb2a0a9fe9fe46695cc0f7bd993e7
        /// </summary>
        /// <param name="obj_id">Identifier of the object at which the
        /// recursive iteration begins.</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which index is traversed</param>
        /// <param name="op">Callback function passing data regarding the
        /// object to the calling application</param>
        /// <param name="op_data">User-defined pointer to data required by the
        /// application for its processing of the object</param>
        /// <returns>On success, returns the return value of the first operator
        /// that returns a positive value, or zero if all members were
        /// processed with no operator returning non-zero. On failure, returns
        /// a negative value if something goes wrong within the library, or the
        /// first negative value returned by an operator.</returns>
        public static herr_t visit
            (hid_t obj_id, H5.index_t idx_type, H5.iter_order_t order, iterate_t op, IntPtr op_data) =>
            CallbackBridge.InvokeObject1(op, op_data, (obj_id, idx_type, order),
                static (s, cb, ctx) => visit_native(s.obj_id, s.idx_type, s.order, cb, ctx));

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ovisit1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t visit_native
            (hid_t obj_id, H5.index_t idx_type, H5.iter_order_t order, IntPtr op, IntPtr op_data);

        /// <summary>
        /// Recursively visits all objects starting from a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaffacf3bd66f4fe074099eae1c80914f2
        /// </summary>
        /// <param name="loc_id">Identifier of a file or group</param>
        /// <param name="obj_name">Name of the object, generally relative to
        /// <paramref name="loc_id"/>, that will serve as root of the iteration</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which index is traversed</param>
        /// <param name="op">Callback function passing data regarding the
        /// object to the calling application</param>
        /// <param name="op_data">User-defined pointer to data required by the
        /// application for its processing of the object</param>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <returns>On success, returns the return value of the first operator
        /// that returns a positive value, or zero if all members were
        /// processed with no operator returning non-zero. On failure, returns
        /// a negative value if something goes wrong within the library, or the
        /// first negative value returned by an operator.</returns>
        public static herr_t visit_by_name
            (hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, iterate_t op, IntPtr op_data, hid_t lapl_id = H5P.DEFAULT) =>
            CallbackBridge.InvokeObject1(op, op_data, (loc_id, obj_name, idx_type, order, lapl_id),
                static (s, cb, ctx) => visit_by_name_native(s.loc_id, s.obj_name, s.idx_type, s.order, cb, ctx, s.lapl_id));

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ovisit_by_name1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t visit_by_name_native
            (hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, IntPtr op, IntPtr op_data, hid_t lapl_id);

        /// <summary>
        /// Recursively visits all objects starting from a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_o.html#gaffacf3bd66f4fe074099eae1c80914f2
        /// </summary>
        /// <param name="loc_id">Identifier of a file or group</param>
        /// <param name="obj_name">Name of the object, generally relative to
        /// <paramref name="loc_id"/>, that will serve as root of the iteration</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which index is traversed</param>
        /// <param name="op">Callback function passing data regarding the
        /// object to the calling application</param>
        /// <param name="op_data">User-defined pointer to data required by the
        /// application for its processing of the object</param>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <returns>On success, returns the return value of the first operator
        /// that returns a positive value, or zero if all members were
        /// processed with no operator returning non-zero. On failure, returns
        /// a negative value if something goes wrong within the library, or the
        /// first negative value returned by an operator.</returns>
        public static herr_t visit_by_name
            (hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, iterate_t op, IntPtr op_data, hid_t lapl_id = H5P.DEFAULT) =>
            CallbackBridge.InvokeObject1(op, op_data, (loc_id, obj_name, idx_type, order, lapl_id),
                static (s, cb, ctx) => visit_by_name_native(s.loc_id, s.obj_name, s.idx_type, s.order, cb, ctx, s.lapl_id));

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ovisit_by_name1", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t visit_by_name_native
            (hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, IntPtr op, IntPtr op_data, hid_t lapl_id);

    }
}
