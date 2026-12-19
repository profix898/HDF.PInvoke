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
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 group operations.
    /// </summary>
    public unsafe sealed partial class H5G
    {
        /// <summary>Creates a stateless H5G instance for compatibility. Call the API directly through <see cref="H5G"/>.</summary>
        public H5G() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5G()
        {
            H5.open();
        }

        /// <summary>
        /// Types of link storage for groups
        /// </summary>
        public enum storage_type_t
        {
            /// <summary>
            /// Unknown link storage type [value = -1].
            /// </summary>
            UNKNOWN = -1,

            /// <summary>
            /// Links in group are stored with a "symbol table"
            /// (this is sometimes called "old-style" groups) [value = 0].
            /// </summary>
            SYMBOL_TABLE,

            /// <summary>
            /// Links are stored in object header [value = 1].
            /// </summary>
            COMPACT,

            /// <summary>
            /// Links are stored in fractal heap and indexed with v2 B-tree
            /// [value = 2].
            /// </summary>
            DENSE
        }

        /// <summary>
        /// Information struct for group
        /// (for H5Gget_info/H5Gget_info_by_name/H5Gget_info_by_idx)
        /// </summary>
        public struct info_t
        {
            /// <summary>
            /// Type of storage for links in group
            /// </summary>
            public storage_type_t storage_type;

            /// <summary>
            /// Number of links in group
            /// </summary>
            public hsize_t nlinks;

            /// <summary>
            /// Current max. creation order value for group
            /// </summary>
            public long max_corder;

            /// <summary>
            /// Whether group has a file mounted on it
            /// </summary>
            public hbool_t mounted;
        }

        /// <summary>
        /// Closes the specified group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga8dbe20b390d2504f0bd3589ed8f4e221
        /// </summary>
        /// <param name="group_id">Group identifier to release.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t group_id);

        /// <summary>
        /// Creates a new group and links it into the file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga86d93295965f750ef25dea2505a711d9
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="name">Absolute or relative name of the link to the
        /// new group</param>
        /// <param name="lcpl_id">Link creation property list identifier</param>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="gapl_id">Group access property list identifier</param>
        /// <returns>Returns a group identifier if successful; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gcreate2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (hid_t loc_id, byte[] name, hid_t lcpl_id = H5P.DEFAULT, hid_t gcpl_id = H5P.DEFAULT, hid_t gapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates a new group and links it into the file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga86d93295965f750ef25dea2505a711d9
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="name">Absolute or relative name of the link to the
        /// new group</param>
        /// <param name="lcpl_id">Link creation property list identifier</param>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="gapl_id">Group access property list identifier</param>
        /// <returns>Returns a group identifier if successful; otherwise returns
        /// a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gcreate2", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (hid_t loc_id, string name, hid_t lcpl_id = H5P.DEFAULT, hid_t gcpl_id = H5P.DEFAULT, hid_t gapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates a new empty group without linking it into the file structure.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#gab52641f0736281faaaae4e3039bbb344
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying the file
        /// in which the new group is to be created</param>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="gapl_id">Group access property list identifier</param>
        /// <returns>Returns a new group identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gcreate_anon"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_anon
            (hid_t loc_id, hid_t gcpl_id = H5P.DEFAULT, hid_t gapl_id = H5P.DEFAULT);

        /// <summary>
        /// Gets a group creation property list identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga0b959a53cbffa48f5d68ce33b43b7ed8
        /// </summary>
        /// <param name="group_id"> Identifier of the group.</param>
        /// <returns>Returns an identifier for the group’s creation property
        /// list if successful. Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gget_create_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_create_plist(hid_t group_id);

        /// <summary>
        /// Flushes all buffers associated with a group to disk.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga1d55dbf931f8003bb329c4340b8fe4d6
        /// </summary>
        /// <param name="group_id">Identifier of the group to be flushed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gflush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t flush(hid_t group_id);

        /// <summary>
        /// Retrieves information about a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#gad4be126ab7bbf2001435e8e70089f3d3
        /// </summary>
        /// <param name="loc_id">Group identifier</param>
        /// <param name="ginfo">Struct in which group information is returned
        /// </param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gget_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info
            (hid_t loc_id, ref info_t ginfo);

        /// <summary>
        /// Retrieves information about a group, according to the group’s
        /// position within an index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga985f27ad1a164d99fa1f58c6de60ab00
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="group_name">Name of group containing group for which
        /// information is to be retrieved</param>
        /// <param name="idx_type">Index type</param>
        /// <param name="order">Order of the count in the index</param>
        /// <param name="n">Position in the index of the group for which
        /// information is retrieved</param>
        /// <param name="ginfo">Struct in which group information is returned</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gget_info_by_idx"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_idx
            (hid_t loc_id, byte[] group_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, ref info_t ginfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves information about a group, according to the group’s
        /// position within an index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga985f27ad1a164d99fa1f58c6de60ab00
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="group_name">Name of group containing group for which
        /// information is to be retrieved</param>
        /// <param name="idx_type">Index type</param>
        /// <param name="order">Order of the count in the index</param>
        /// <param name="n">Position in the index of the group for which
        /// information is retrieved</param>
        /// <param name="ginfo">Struct in which group information is returned</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gget_info_by_idx", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_idx
            (hid_t loc_id, string group_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, ref info_t ginfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves information about a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#gadedd0c73c98f2ada69305f2992c3300e
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="name">Name of group for which information is to be
        /// retrieved</param>
        /// <param name="ginfo">Struct in which group information is returned</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gget_info_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_name
            (hid_t loc_id, byte[] name, ref info_t ginfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves information about a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#gadedd0c73c98f2ada69305f2992c3300e
        /// </summary>
        /// <param name="loc_id">File or group identifier</param>
        /// <param name="name">Name of group for which information is to be
        /// retrieved</param>
        /// <param name="ginfo">Struct in which group information is returned</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Managed strings are marshalled as UTF-8.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gget_info_by_name", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_name
            (hid_t loc_id, string name, ref info_t ginfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an existing group with a group access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#gadab91e2dd7a7e253dcc0e4fe04b81403
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying the
        /// location of the group to be opened</param>
        /// <param name="name">Name of the group to open</param>
        /// <param name="gapl_id">Group access property list identifier</param>
        /// <returns>Returns a group identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gopen2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t loc_id, byte[] name, hid_t gapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an existing group with a group access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#gadab91e2dd7a7e253dcc0e4fe04b81403
        /// </summary>
        /// <param name="loc_id">File or group identifier specifying the
        /// location of the group to be opened</param>
        /// <param name="name">Name of the group to open</param>
        /// <param name="gapl_id">Group access property list identifier</param>
        /// <returns>Returns a group identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Gopen2", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t loc_id, string name, hid_t gapl_id = H5P.DEFAULT);

        /// <summary>
        /// Refreshes all buffers associated with a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_g.html#ga0a8bdd0eb1b001222c27d3d39a909840
        /// </summary>
        /// <param name="group_id">Identifier of the group to be refreshed.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Grefresh"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t refresh(hid_t group_id);

    }
}
