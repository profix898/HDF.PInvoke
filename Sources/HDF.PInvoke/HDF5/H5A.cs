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
using H5O_msg_crt_idx_t = System.UInt32;
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using htri_t = System.Int32;
using size_t = System.IntPtr;
using ssize_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 attribute operations.
    /// </summary>
    public unsafe sealed partial class H5A
    {
        /// <summary>Creates a stateless H5A instance for compatibility. Call the API directly through <see cref="H5A"/>.</summary>
        public H5A() { }

        /// <summary>
        /// Information struct for attribute
        /// (for H5Aget_info/H5Aget_info_by_idx)
        /// </summary>
        public struct info_t
        {
            /// <summary>
            /// Indicate if creation order is valid
            /// </summary>
            public hbool_t corder_valid;

            /// <summary>
            /// Creation order
            /// </summary>
            public H5O_msg_crt_idx_t corder;

            /// <summary>
            /// Character set of attribute name
            /// </summary>
            public H5T.cset_t cset;

            /// <summary>
            /// Size of raw data
            /// </summary>
            public hsize_t data_size;
        };

        /// <summary>
        /// Delegate for H5Aiterate2() callbacks
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html
        /// </summary>
        /// <param name="location_id">The location identifier for the group or
        /// dataset being iterated over</param>
        /// <param name="attr_name">The name of the current object attribute.</param>
        /// <param name="ainfo">The attribute’s <code>info</code>struct</param>
        /// <param name="op_data">A pointer referencing operator data passed
        /// to <code>iterate</code></param>
        /// <returns>Valid return values from an operator and the resulting
        /// H5Aiterate2 and op behavior are as follows: Zero causes the iterator
        /// to continue, returning zero when all attributes have been processed.
        /// A positive value causes the iterator to immediately return that
        /// positive value, indicating short-circuit success. The iterator can
        /// be restarted at the next attribute, as indicated by the return
        /// value of <code>n</code>. A negative value causes the iterator to
        /// immediately return that value, indicating failure. The iterator can
        /// be restarted at the next attribute, as indicated by the return value
        /// of <code>n</code>.</returns>
        public delegate herr_t operator_t
            (hid_t location_id, IntPtr attr_name, ref info_t ainfo,
            IntPtr op_data);

        /// <summary>
        /// Closes the specified attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gaef4394b661e2c930879e9868e122bdda
        /// </summary>
        /// <param name="attr_id">Attribute to release access to.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t attr_id);

        /// <summary>
        /// Creates an attribute attached to a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga4f4e5248c09f689633079ed8afc0b308
        /// </summary>
        /// <param name="loc_id">Location or object identifier</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="type_id">Attribute datatype identifier</param>
        /// <param name="space_id">Attribute dataspace identifier</param>
        /// <param name="acpl_id">Attribute creation property list identifier</param>
        /// <param name="aapl_id">Attribute access property list identifier</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Acreate2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (hid_t loc_id, byte[] attr_name, hid_t type_id, hid_t space_id, hid_t acpl_id = H5P.DEFAULT, hid_t aapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates an attribute attached to a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga4f4e5248c09f689633079ed8afc0b308
        /// </summary>
        /// <param name="loc_id">Location or object identifier</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="type_id">Attribute datatype identifier</param>
        /// <param name="space_id">Attribute dataspace identifier</param>
        /// <param name="acpl_id">Attribute creation property list identifier</param>
        /// <param name="aapl_id">Attribute access property list identifier</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Acreate2", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create
            (hid_t loc_id, string attr_name, hid_t type_id, hid_t space_id, hid_t acpl_id = H5P.DEFAULT, hid_t aapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates an attribute attached to a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga004160c28e281455ec48aa7fe557ef8a
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name, relative to <paramref name="loc_id"/>,
        /// of object that attribute is to be attached to</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="type_id">Attribute datatype identifier</param>
        /// <param name="space_id">Attribute dataspace identifier</param>
        /// <param name="acpl_id">Attribute creation property list identifier</param>
        /// <param name="aapl_id">Attribute access property list identifier</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Acreate_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_by_name
            (hid_t loc_id, byte[] obj_name, byte[] attr_name, hid_t type_id, hid_t space_id, hid_t acpl_id = H5P.DEFAULT, hid_t aapl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Creates an attribute attached to a specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga004160c28e281455ec48aa7fe557ef8a
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name, relative to <paramref name="loc_id"/>,
        /// of object that attribute is to be attached to</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="type_id">Attribute datatype identifier</param>
        /// <param name="space_id">Attribute dataspace identifier</param>
        /// <param name="acpl_id">Attribute creation property list identifier</param>
        /// <param name="aapl_id">Attribute access property list identifier</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Acreate_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_by_name
            (hid_t loc_id, string obj_name, string attr_name, hid_t type_id, hid_t space_id, hid_t acpl_id = H5P.DEFAULT, hid_t aapl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Deletes an attribute from a specified location.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gada9fa3d6db52329f1fd55662de6ff6ba
        /// </summary>
        /// <param name="loc_id">Identifier of the dataset, group, or named
        /// datatype to have the attribute deleted from.</param>
        /// <param name="name">Name of the attribute to delete.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Adelete"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t delete(hid_t loc_id, byte[] name);

        /// <summary>
        /// Deletes an attribute from a specified location.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gada9fa3d6db52329f1fd55662de6ff6ba
        /// </summary>
        /// <param name="loc_id">Identifier of the dataset, group, or named
        /// datatype to have the attribute deleted from.</param>
        /// <param name="name">Name of the attribute to delete.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Adelete", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t delete(hid_t loc_id, string name);

        /// <summary>
        /// Deletes an attribute from an object according to index order.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga06711a4e77ff8ab49e427010fd38ac9e
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location, from
        /// which attribute is to be removed</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which to iterate over index</param>
        /// <param name="n">Offset within index</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Adelete_by_idx"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t delete_by_idx
            (hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Deletes an attribute from an object according to index order.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga06711a4e77ff8ab49e427010fd38ac9e
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location, from
        /// which attribute is to be removed</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which to iterate over index</param>
        /// <param name="n">Offset within index</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Adelete_by_idx", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t delete_by_idx
            (hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Removes an attribute from a specified location.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gacbf689308f851428dd641b64f5f94feb
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location, from
        /// which attribute is to be removed</param>
        /// <param name="attr_name">Name of attribute to delete</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Adelete_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t delete_by_name
            (hid_t loc_id, byte[] obj_name, byte[] attr_name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Removes an attribute from a specified location.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gacbf689308f851428dd641b64f5f94feb
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location, from
        /// which attribute is to be removed</param>
        /// <param name="attr_name">Name of attribute to delete</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Adelete_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t delete_by_name
            (hid_t loc_id, string obj_name, string attr_name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Determines whether an attribute with a given name exists on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga293b5be270d90cd5e47f782ca9aec80b
        /// </summary>
        /// <param name="obj_id">Object identifier</param>
        /// <param name="attr_name">Attribute name</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, or 0 (zero), for <code>FALSE</code>. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aexists"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exists(hid_t obj_id, byte[] attr_name);

        /// <summary>
        /// Determines whether an attribute with a given name exists on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga293b5be270d90cd5e47f782ca9aec80b
        /// </summary>
        /// <param name="obj_id">Object identifier</param>
        /// <param name="attr_name">Attribute name</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, or 0 (zero), for <code>FALSE</code>. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aexists", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exists(hid_t obj_id, string attr_name);

        /// <summary>
        /// Determines whether an attribute with a given name exists on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gaa1d2305651a4524f6aa0f8b56eec1a37
        /// </summary>
        /// <param name="loc_id">Location identifier</param>
        /// <param name="obj_name">Object name</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, or 0 (zero), for <code>FALSE</code>. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aexists_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exists_by_name
            (hid_t loc_id, byte[] obj_name, byte[] attr_name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Determines whether an attribute with a given name exists on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gaa1d2305651a4524f6aa0f8b56eec1a37
        /// </summary>
        /// <param name="loc_id">Location identifier</param>
        /// <param name="obj_name">Object name</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <returns>When successful, returns a positive value, for
        /// <code>TRUE</code>, or 0 (zero), for <code>FALSE</code>. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>Managed strings are marshalled as UTF-8.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aexists_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exists_by_name
            (hid_t loc_id, string obj_name, string attr_name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Gets an attribute creation property list identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga0f6b545850bd21f128904eff51df226d
        /// </summary>
        /// <param name="attr_id">Identifier of the attribute.</param>
        /// <returns>Returns an identifier for the attribute’s creation property
        /// list if successful. Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_create_plist"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_create_plist(hid_t attr_id);

        /// <summary>
        /// Retrieves attribute information, by attribute identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gae3f1b7b87240b461f7827a8783acc08a
        /// </summary>
        /// <param name="attr_id">Attribute identifier</param>
        /// <param name="ainfo">Attribute information struct</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info(hid_t attr_id, ref info_t ainfo);

        /// <summary>
        /// Retrieves attribute information, by attribute index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gad110910cb227c15fdca938a642714fe9
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="ainfo">Struct containing returned attribute
        /// information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_info_by_idx"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_idx
            (hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, ref info_t ainfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves attribute information, by attribute index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gad110910cb227c15fdca938a642714fe9
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="ainfo">Struct containing returned attribute
        /// information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_info_by_idx", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_idx
            (hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, ref info_t ainfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves attribute information, by attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga258f03e12b4f49ad33ba72d17a9e2faf
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="ainfo">Struct containing returned attribute
        /// information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_info_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_name
            (hid_t loc_id, byte[] obj_name, byte[] attr_name, ref info_t ainfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Retrieves attribute information, by attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga258f03e12b4f49ad33ba72d17a9e2faf
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="attr_name">Attribute name</param>
        /// <param name="ainfo">Struct containing returned attribute
        /// information</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_info_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_info_by_name
            (hid_t loc_id, string obj_name, string attr_name, ref info_t ainfo, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Gets an attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html
        /// </summary>
        /// <param name="attr_id">Identifier of the attribute.</param>
        /// <param name="size">The size of the buffer to store the name
        /// in.</param>
        /// <param name="name">Destination for the name, or null to query its UTF-8 byte length.</param>
        /// <returns>Returns the length of the attribute's name, which may be
        /// longer than <code>buf_size</code>, if successful. Otherwise returns
        /// a negative value.</returns>
        public static ssize_t get_name(hid_t attr_id, size_t size, byte[]? name)
        {
            if (size.ToInt64() < 0 || name != null && size.ToInt64() > name.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            return get_name_array_native(attr_id, name == null ? IntPtr.Zero : size, name);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial ssize_t get_name_array_native(hid_t attr_id, size_t size, byte[]? name);

        /// <summary>
        /// Gets an attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html
        /// </summary>
        /// <param name="attr_id">Identifier of the attribute.</param>
        /// <param name="size">The size of the buffer to store the name
        /// in.</param>
        /// <param name="name">Buffer to store name in.</param>
        /// <returns>Returns the length of the attribute's name, which may be
        /// longer than <code>buf_size</code>, if successful. Otherwise returns
        /// a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static ssize_t get_name(
            hid_t attr_id, size_t size, StringBuilder? name)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    // Native HDF5 rejects a null buffer with a nonzero size instead of reporting the length.
                    var result = get_name_utf8(attr_id, buffer == null ? IntPtr.Zero : size, buffer);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Aget_name</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_name_utf8(
            hid_t attr_id, size_t size, byte* buffer);

        /// <summary>
        /// Gets an attribute name, by attribute index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="name">Attribute name</param>
        /// <param name="size">Size, in bytes, of attribute name</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns attribute name size, in bytes, if successful;
        /// otherwise returns a negative value.</returns>
        public static ssize_t get_name_by_idx(hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, byte[]? name, size_t size, hid_t lapl_id = H5P.DEFAULT)
        {
            if (size.ToInt64() < 0 || name != null && size.ToInt64() > name.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            return get_name_by_idx_array_native(loc_id, obj_name, idx_type, order, n, name, name == null ? IntPtr.Zero : size, lapl_id);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_name_by_idx"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial ssize_t get_name_by_idx_array_native(hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, byte[]? name, size_t size, hid_t lapl_id);

        /// <summary>
        /// Gets an attribute name, by attribute index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="name">Attribute name</param>
        /// <param name="size">Size, in bytes, of attribute name</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns attribute name size, in bytes, if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static ssize_t get_name_by_idx(hid_t loc_id, string obj_name,
            H5.index_t idx_type, H5.iter_order_t order, hsize_t n,
            StringBuilder? name, size_t size, hid_t lapl_id = H5P.DEFAULT)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_name_by_idx_utf8(loc_id, obj_name, idx_type, order, n, buffer, buffer == null ? IntPtr.Zero : size, lapl_id);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Aget_name_by_idx</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_name_by_idx", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_name_by_idx_utf8(hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, byte* buffer, size_t size, hid_t lapl_id);

        /// <summary>
        /// Gets an attribute name, by attribute index position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga4c552b2db32371f8ea20d87475313fb6
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="name">Attribute name</param>
        /// <param name="size">Size, in bytes, of attribute name</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns attribute name size, in bytes, if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_name_by_idx", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial ssize_t get_name_by_idx(hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, IntPtr name, size_t size, hid_t lapl_id);

        /// <summary>
        /// Gets a copy of the dataspace for an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga9e21e544119d03f9342530b45a71d74d
        /// </summary>
        /// <param name="attr_id">Identifier of an attribute.</param>
        /// <returns>Returns attribute dataspace identifier if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_space"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_space(hid_t attr_id);

        /// <summary>
        /// Returns the amount of storage required for an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gabd11c8e11db0adde706e41a24a832f06
        /// </summary>
        /// <param name="attr_id">Identifier of the attribute to query.</param>
        /// <returns>Returns the amount of storage size allocated for the
        /// attribute; otherwise returns 0 (zero).</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_storage_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hsize_t get_storage_size(hid_t attr_id);

        /// <summary>
        /// Returns the amount of storage required for an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga0b070b714b2e535df2e1cb3005026a44
        /// </summary>
        /// <param name="attr_id">Identifier of an attribute.</param>
        /// <returns>Returns a datatype identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aget_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_type(hid_t attr_id);

        /// <summary>
        /// Calls user-defined function for each attribute on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga9315a22b60468b6e996559b1b8a77251
        /// </summary>
        /// <param name="obj_id">Identifier for object to which attributes are
        /// attached; may be group, dataset, or named datatype.</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which to iterate over index</param>
        /// <param name="n">Initial and returned offset within index</param>
        /// <param name="op">User-defined function to pass each attribute to</param>
        /// <param name="op_data">User data to pass through to and to be
        /// returned by iterator operator function</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value. Further note that this function returns
        /// the return value of the last operator if it was non-zero, which
        /// can be a negative value, zero if all attributes were processed, or
        /// a positive value indicating short-circuit success
        /// </returns>
        public static herr_t iterate
            (hid_t obj_id, H5.index_t idx_type, H5.iter_order_t order, ref hsize_t n, operator_t op, IntPtr op_data)
        {
            fixed (hsize_t* nPtr = &n)
            {
                return CallbackBridge.InvokeAttr(op, op_data, (obj_id, idx_type, order, NPtr: (IntPtr)nPtr),
                    static (s, cb, ctx) => iterate_native(s.obj_id, s.idx_type, s.order, ref *(hsize_t*)s.NPtr, cb, ctx));
            }
        }

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aiterate2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t iterate_native
            (hid_t obj_id, H5.index_t idx_type, H5.iter_order_t order, ref hsize_t n, IntPtr op, IntPtr op_data);

        /// <summary>
        /// Calls user-defined function for each attribute on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga75db973d69b61f673f5cdf21ac624cef
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which to iterate over index</param>
        /// <param name="n">Initial and returned offset within index</param>
        /// <param name="op">User-defined function to pass each attribute to</param>
        /// <param name="op_data">User data to pass through to and to be
        /// returned by iterator operator function</param>
        /// <param name="lapd_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value. Further note that this function returns
        /// the return value of the last operator if it was non-zero, which can
        /// be a negative value, zero if all attributes were processed, or a
        /// positive value indicating short-circuit success</returns>
        public static herr_t iterate_by_name(hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, ref hsize_t n, operator_t op, IntPtr op_data, hid_t lapd_id = H5P.DEFAULT)
        {
            fixed (hsize_t* nPtr = &n)
            {
                return CallbackBridge.InvokeAttr(op, op_data, (loc_id, obj_name, idx_type, order, NPtr: (IntPtr)nPtr, lapd_id),
                    static (s, cb, ctx) => iterate_by_name_native(s.loc_id, s.obj_name, s.idx_type, s.order, ref *(hsize_t*)s.NPtr, cb, ctx, s.lapd_id));
            }
        }

        /// <summary>Iterates attributes using an encoded object name and a native callback pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aiterate_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t iterate_by_name_native(hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, ref hsize_t n, IntPtr op, IntPtr op_data, hid_t lapd_id);

        /// <summary>
        /// Calls user-defined function for each attribute on an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga75db973d69b61f673f5cdf21ac624cef
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Order in which to iterate over index</param>
        /// <param name="n">Initial and returned offset within index</param>
        /// <param name="op">User-defined function to pass each attribute to</param>
        /// <param name="op_data">User data to pass through to and to be
        /// returned by iterator operator function</param>
        /// <param name="lapd_id">Link access property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value. Further note that this function returns
        /// the return value of the last operator if it was non-zero, which can
        /// be a negative value, zero if all attributes were processed, or a
        /// positive value indicating short-circuit success</returns>
        /// <remarks>Managed strings are marshalled as UTF-8.</remarks>
        public static herr_t iterate_by_name(hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, ref hsize_t n, operator_t op, IntPtr op_data, hid_t lapd_id = H5P.DEFAULT)
        {
            fixed (hsize_t* nPtr = &n)
            {
                return CallbackBridge.InvokeAttr(op, op_data, (loc_id, obj_name, idx_type, order, NPtr: (IntPtr)nPtr, lapd_id),
                    static (s, cb, ctx) => iterate_by_name_native(s.loc_id, s.obj_name, s.idx_type, s.order, ref *(hsize_t*)s.NPtr, cb, ctx, s.lapd_id));
            }
        }

        /// <summary>Iterates attributes using a managed object name and a native callback pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aiterate_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t iterate_by_name_native(hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, ref hsize_t n, IntPtr op, IntPtr op_data, hid_t lapd_id);

        /// <summary>
        /// Opens an attribute for an object specified by object identifier
        /// and attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga59863b205b6d93b2145f0fbca49656f7
        /// </summary>
        /// <param name="obj_id">Identifer for object to which attribute is
        /// attached</param>
        /// <param name="attr_name">Name of attribute to open</param>
        /// <param name="aapl_id">Attribute access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aopen"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t obj_id, byte[] attr_name, hid_t aapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an attribute for an object specified by object identifier
        /// and attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga59863b205b6d93b2145f0fbca49656f7
        /// </summary>
        /// <param name="obj_id">Identifer for object to which attribute is
        /// attached</param>
        /// <param name="attr_name">Name of attribute to open</param>
        /// <param name="aapl_id">Attribute access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aopen", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open
            (hid_t obj_id, string attr_name, hid_t aapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an attribute for an object specified by attribute index
        /// position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gab1451cdff4f77dcf9feaee83c8179b2d
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="aapl_id">Attribute access property list</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aopen_by_idx"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_idx
            (hid_t loc_id, byte[] obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, hid_t aapl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an attribute for an object specified by attribute index
        /// position.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gab1451cdff4f77dcf9feaee83c8179b2d
        /// </summary>
        /// <param name="loc_id">Location of object to which attribute is
        /// attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to location</param>
        /// <param name="idx_type">Type of index</param>
        /// <param name="order">Index traversal order</param>
        /// <param name="n">Attribute’s position in index</param>
        /// <param name="aapl_id">Attribute access property list</param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aopen_by_idx", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_idx
            (hid_t loc_id, string obj_name, H5.index_t idx_type, H5.iter_order_t order, hsize_t n, hid_t aapl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an attribute for an object by object name and attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gadb49a0b5b9798d2e944d877adba8ae10
        /// </summary>
        /// <param name="loc_id">Location from which to find object to which
        /// attribute is attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to <paramref name="loc_id"/></param>
        /// <param name="attr_name">Name of attribute to open</param>
        /// <param name="aapl_id">Attribute access property list </param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aopen_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_name
            (hid_t loc_id, byte[] obj_name, byte[] attr_name, hid_t aapl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Opens an attribute for an object by object name and attribute name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gadb49a0b5b9798d2e944d877adba8ae10
        /// </summary>
        /// <param name="loc_id">Location from which to find object to which
        /// attribute is attached</param>
        /// <param name="obj_name">Name of object to which attribute is
        /// attached, relative to <paramref name="loc_id"/></param>
        /// <param name="attr_name">Name of attribute to open</param>
        /// <param name="aapl_id">Attribute access property list </param>
        /// <param name="lapl_id">Link access property list</param>
        /// <returns>Returns an attribute identifier if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aopen_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t open_by_name
            (hid_t loc_id, string obj_name, string attr_name, hid_t aapl_id = H5P.DEFAULT, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Reads an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gaacb27a997f7c98e8a833d0fd63b58f1c
        /// </summary>
        /// <param name="attr_id">Identifier of an attribute to read.</param>
        /// <param name="type_id"> Identifier of the attribute datatype
        /// (in memory).</param>
        /// <param name="buf">Buffer for data to be read.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Aread"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t read
            (hid_t attr_id, hid_t type_id, IntPtr buf);

        /// <summary>
        /// Renames an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga490dcd6db246c1fda7295badfce28203
        /// </summary>
        /// <param name="loc_id">Location of the attribute.</param>
        /// <param name="old_name">Name of the attribute to be changed.</param>
        /// <param name="new_name">New name for the attribute.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.S</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Arename"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t rename
            (hid_t loc_id, byte[] old_name, byte[] new_name);

        /// <summary>
        /// Renames an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga490dcd6db246c1fda7295badfce28203
        /// </summary>
        /// <param name="loc_id">Location of the attribute.</param>
        /// <param name="old_name">Name of the attribute to be changed.</param>
        /// <param name="new_name">New name for the attribute.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Arename", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t rename
            (hid_t loc_id, string old_name, string new_name);

        /// <summary>
        /// Renames an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga21f8483c935d72187b98f5e7c2056140
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location, whose
        /// attribute is to be renamed</param>
        /// <param name="old_attr_name">Prior attribute name</param>
        /// <param name="new_attr_name">New attribute name</param>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Arename_by_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t rename_by_name
            (hid_t loc_id, byte[] obj_name, byte[] old_attr_name, byte[] new_attr_name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Renames an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#ga21f8483c935d72187b98f5e7c2056140
        /// </summary>
        /// <param name="loc_id">Location or object identifier; may be dataset
        /// or group</param>
        /// <param name="obj_name">Name of object, relative to location, whose
        /// attribute is to be renamed</param>
        /// <param name="old_attr_name">Prior attribute name</param>
        /// <param name="new_attr_name">New attribute name</param>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Arename_by_name", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t rename_by_name
            (hid_t loc_id, string obj_name, string old_attr_name, string new_attr_name, hid_t lapl_id = H5P.DEFAULT);

        /// <summary>
        /// Writes data to an attribute.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_a.html#gab70871e205d57450c83efd9912be2b5c
        /// </summary>
        /// <param name="attr_id">Identifier of an attribute to write.</param>
        /// <param name="mem_type_id">Identifier of the attribute datatype
        /// (in memory).</param>
        /// <param name="buf">Data to be written.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Awrite"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t write
            (hid_t attr_id, hid_t mem_type_id, IntPtr buf);
    }
}
