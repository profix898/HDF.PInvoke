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
using off_t = System.IntPtr;
using prp_close_func_t = HDF.PInvoke.H5P.prp_cb1_t;
using prp_copy_func_t = HDF.PInvoke.H5P.prp_cb1_t;
using prp_create_func_t = HDF.PInvoke.H5P.prp_cb1_t;
using prp_delete_func_t = HDF.PInvoke.H5P.prp_cb2_t;
using prp_get_func_t = HDF.PInvoke.H5P.prp_cb2_t;
using prp_set_func_t = HDF.PInvoke.H5P.prp_cb2_t;
using size_t = System.IntPtr;
using ssize_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 property-list operations and predefined property-list identifiers.
    /// </summary>
    public unsafe sealed partial class H5P
    {
        /// <summary>Creates a stateless H5P instance for compatibility. Call the API directly through <see cref="H5P"/>.</summary>
        public H5P() { }

        /// <summary>Caches the optional H5Pget_fapl_direct export after successful resolution.</summary>
#if NETSTANDARD2_0
        private static get_fapl_direct_delegate? H5Pget_fapl_directCache;
#else
        private static IntPtr H5Pget_fapl_directCache;
#endif

        /// <summary>Caches the optional H5Pset_fapl_direct export after successful resolution.</summary>
#if NETSTANDARD2_0
        private static set_fapl_direct_delegate? H5Pset_fapl_directCache;
#else
        private static IntPtr H5Pset_fapl_directCache;
#endif

        /// <summary>Caches the optional H5Pset_fapl_windows export after successful resolution.</summary>
#if NETSTANDARD2_0
        private static set_fapl_windows_delegate? H5Pset_fapl_windowsCache;
#else
        private static IntPtr H5Pset_fapl_windowsCache;
#endif

        /* Common creation order flags (for links in groups and attributes on
         * objects) */
        /// <summary>
        /// Enables tracking of object creation order.
        /// </summary>
        public const uint CRT_ORDER_TRACKED = 0x0001;

        /// <summary>
        /// Enables indexing of tracked object creation order.
        /// </summary>
        public const uint CRT_ORDER_INDEXED = 0x0002;

        /// <summary>
        /// Default value for all property list classes
        /// </summary>
        public const hid_t DEFAULT = 0;

        /* Define property list class callback function pointer types */
        /// <summary>
        /// Invoked when a property list is created from its registered class.
        /// </summary>
        /// <param name="prop_id">The property-list identifier.</param>
        /// <param name="create_data">The caller-provided context registered with this callback.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t cls_create_func_t
        (hid_t prop_id, IntPtr create_data);

        /// <summary>
        /// Invoked when a property list is copied.
        /// </summary>
        /// <param name="new_prop_id">The identifier of the newly copied property list.</param>
        /// <param name="old_prop_id">The identifier of the source property list.</param>
        /// <param name="copy_data">The caller-provided context registered with this callback.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t cls_copy_func_t
        (hid_t new_prop_id, hid_t old_prop_id, IntPtr copy_data);

        /// <summary>
        /// Invoked when a property list is closed.
        /// </summary>
        /// <param name="prop_id">The property-list identifier.</param>
        /// <param name="close_data">The caller-provided context registered with this callback.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t cls_close_func_t
        (hid_t prop_id, IntPtr close_data);

        /* Define property list callback function pointer types */

        /// <summary>
        /// Processes a named property value without a property-list identifier.
        /// </summary>
        /// <param name="name">Borrowed UTF-8 pointer to the property name.</param>
        /// <param name="size">The buffer or value size in bytes.</param>
        /// <param name="value">The address of the property value.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t prp_cb1_t
        (IntPtr name, size_t size, IntPtr value);

        /// <summary>
        /// Processes a named property value within a specified property list.
        /// </summary>
        /// <param name="prop_id">The property-list identifier.</param>
        /// <param name="name">Borrowed UTF-8 pointer to the property name.</param>
        /// <param name="size">The buffer or value size in bytes.</param>
        /// <param name="value">The address of the property value.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t prp_cb2_t
        (hid_t prop_id, IntPtr name, size_t size, IntPtr value);

        /// <summary>
        /// Compares two property values using the native ordering convention.
        /// </summary>
        /// <param name="value1">The address of the first property value.</param>
        /// <param name="value2">The address of the second property value.</param>
        /// <param name="size">The buffer or value size in bytes.</param>
        /// <returns>A negative value, zero, or a positive value when the first value compares less than, equal to, or greater than the second.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int prp_compare_func_t
        (IntPtr value1, IntPtr value2, size_t size);

        /* Define property list iteration function type */
        /// <summary>
        /// Visits a property during property-list iteration.
        /// </summary>
        /// <param name="id">The property-list identifier.</param>
        /// <param name="name">The decoded UTF-8 property name.</param>
        /// <param name="iter_data">The opaque caller-provided callback context.</param>
        /// <returns>Zero to continue iteration, a positive value to stop successfully, or a negative value on error.</returns>
        public delegate herr_t iterate_t
            (hid_t id, string name, IntPtr iter_data);

        /// <summary>
        /// Adds a path to the list of paths that will be searched in the
        /// destination file for a matching committed datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpypl_id">Object copy property list identifier.</param>
        /// <param name="path">The path to be added.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Padd_merge_committed_dtype_path"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t add_merge_committed_dtype_path
            (hid_t ocpypl_id, byte[] path);

        /// <summary>
        /// Adds a path to the list of paths that will be searched in the
        /// destination file for a matching committed datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpypl_id">Object copy property list identifier.</param>
        /// <param name="path">The path to be added.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Padd_merge_committed_dtype_path", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t add_merge_committed_dtype_path
            (hid_t ocpypl_id, string path);

        /// <summary>
        /// Verifies that all required filters are available.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <returns>Returns 1 if all filters are available and 0 if one or
        /// more is not currently available. Returns a negative value
        /// on error.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pall_filters_avail"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t all_filters_avail(hid_t plist_id);

        /// <summary>
        /// Terminates access to a property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of the property list to which
        /// access is terminated.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close(hid_t plist);

        /// <summary>
        /// Closes an existing property list class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="cls">Property list class to close</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pclose_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close_class(hid_t cls);

        /// <summary>
        /// Copies an existing property list to create a new property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of property list to duplicate.</param>
        /// <returns>Returns a property list identifier if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pcopy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t copy(hid_t plist);

        /// <summary>
        /// Copies a property from one list or class to another.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dst_id">Identifier of the destination property list or
        /// class</param>
        /// <param name="src_id">Identifier of the source property list or
        /// class</param>
        /// <param name="name">Name of the property to copy</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pcopy_prop", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t copy_prop
            (hid_t dst_id, hid_t src_id, string name);

        /// <summary>
        /// Creates a new property list as an instance of a property list class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="cls_id">The class of the property list to create.</param>
        /// <returns>Returns a property list identifier (<code>plist</code>)
        /// if successful; otherwise Fail (-1).</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pcreate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create(hid_t cls_id);

        /// <summary>
        /// Creates a new property list class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="parent_class">Property list class to inherit from or
        /// <code>NULL</code></param>
        /// <param name="name">Name of property list class to register</param>
        /// <param name="create">Callback routine called when a property list
        /// is created</param>
        /// <param name="create_data">Pointer to user-defined class create data,
        /// to be passed along to class create callback</param>
        /// <param name="copy">Callback routine called when a property list is
        /// copied</param>
        /// <param name="copy_data">Pointer to user-defined class copy data, to
        /// be passed along to class copy callback</param>
        /// <param name="close">Callback routine called when a property list is
        /// being closed</param>
        /// <param name="close_data">Pointer to user-defined class close data,
        /// to be passed along to class close callback</param>
        /// <returns>On success, returns a valid property list class identifier;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static hid_t create_class(hid_t parent_class, string name, cls_create_func_t? create, IntPtr create_data, cls_copy_func_t? copy, IntPtr copy_data, cls_close_func_t? close, IntPtr close_data)
        {
            CallbackRoots.ValidateLifetime(create);
            CallbackRoots.ValidateLifetime(copy);
            CallbackRoots.ValidateLifetime(close);
            var result = create_class_native(parent_class, name, create, create_data, copy, copy_data, close, close_data);
            if (result >= 0)
            {
                CallbackRoots.Retain(create);
                CallbackRoots.Retain(copy);
                CallbackRoots.Retain(close);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pcreate_class", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial hid_t create_class_native(hid_t parent_class, string name, cls_create_func_t? create, IntPtr create_data, cls_copy_func_t? copy, IntPtr copy_data, cls_close_func_t? close, IntPtr close_data);

        /// <summary>
        /// Compares two property lists or classes for equality.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="id1">First property object to be compared</param>
        /// <param name="id2">Second property object to be compared</param>
        /// <returns>Returns 1 if equal; 0 if unequal. Returns a negative value
        /// on error.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pequal"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t equal(hid_t id1, hid_t id2);

        /// <summary>
        /// Queries whether a property name exists in a property list or class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="id">Identifier for the property to query</param>
        /// <param name="name">Name of property to check for</param>
        /// <returns>Returns 1 if the property exists in the property object;
        /// 0 if the property does not exist. Returns a negative value
        /// on error.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pexist", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t exist(hid_t id, string name);

        /// <summary>
        /// Determines whether fill value is defined.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="status">Status of fill value in property list.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pfill_value_defined"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t H5Pfill_value_defined
            (hid_t plist_id, ref H5D.fill_value_t status);

        /// <inheritdoc cref="H5Pfill_value_defined"/>
        public static herr_t fill_value_defined(hid_t plist_id, ref H5D.fill_value_t status) =>
            H5Pfill_value_defined(plist_id, ref status);

        /// <summary>
        /// Clears the list of paths stored in the object copy property list
        /// <paramref name="ocpypl_id"/>.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpypl_id">Object copy property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pfree_merge_committed_dtype_paths"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t free_merge_committed_dtype_paths
            (hid_t ocpypl_id);

        /// <summary>
        /// Queries the value of a property.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plid">Identifier of the property list to query</param>
        /// <param name="name">Name of property to query</param>
        /// <param name="value">Pointer to a location to which to copy the
        /// value of of the property</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get
            (hid_t plid, string name, IntPtr value);

        /// <summary>
        /// Retrieves the current settings for alignment properties from a file
        /// access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of a file access property list.</param>
        /// <param name="threshold">Pointer to location of return threshold
        /// value.</param>
        /// <param name="alignment">Pointer to location of return alignment
        /// value.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_alignment"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_alignment
            (hid_t plist, ref hsize_t threshold, ref hsize_t alignment);

        /// <summary>
        /// Retrieves the timing for storage space allocation.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="alloc_time">When to allocate dataset storage space.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_alloc_time"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_alloc_time
            (hid_t plist_id, ref H5D.alloc_time_t alloc_time);

        /// <summary>
        /// Retrieves the values of the append property that is set up in the
        /// dataset access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl_id">Dataset access property list identifier.</param>
        /// <param name="ndims">The number of elements for
        /// <paramref name="boundary"/>.</param>
        /// <param name="boundary">The dimension sizes used to determine the
        /// boundary.</param>
        /// <param name="func">The user-defined callback function.</param>
        /// <param name="udata">The user-defined input data.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A non-null boundary buffer has fewer than ndims elements.</exception>
        public static herr_t get_append_flush(hid_t dapl_id, uint ndims, [In][Out] hsize_t[]? boundary, ref H5D.append_cb_t? func, ref IntPtr udata)
        {
            // Native HDF5 writes ndims entries whenever a boundary buffer is supplied.
            if (boundary != null && boundary.LongLength < ndims)
            {
                throw new ArgumentException("The boundary buffer must contain at least ndims elements.", nameof(boundary));
            }

            // Callback outputs are borrowed; convert them only after native success.
            var result = get_append_flush_native(dapl_id, ndims, boundary, out var funcPointer, ref udata);

            if (result >= 0)
            {
                func = funcPointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5D.append_cb_t>(funcPointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_append_flush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_append_flush_native(hid_t dapl_id, uint ndims, hsize_t[]? boundary, out IntPtr func, ref IntPtr udata);

        /// <summary>
        /// Retrieves tracking and indexing settings for attribute creation order.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpl_id">Object (group or dataset) creation property
        /// list identifier</param>
        /// <param name="crt_order_flags">Flags specifying whether to track and
        /// index attribute creation order</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_attr_creation_order"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_attr_creation_order
            (hid_t ocpl_id, ref uint crt_order_flags);

        /// <summary>
        /// Retrieves attribute storage phase change thresholds.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpl_id">Object creation property list identifier</param>
        /// <param name="max_compact">Maximum number of attributes to be stored
        /// in compact storage</param>
        /// <param name="min_dense">Minimum number of attributes to be stored
        /// in dense storage</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_attr_phase_change"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_attr_phase_change
            (hid_t ocpl_id, ref uint max_compact, ref uint min_dense);

        /// <summary>
        /// Gets B-tree split ratios for a dataset transfer property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">The dataset transfer property list identifier.</param>
        /// <param name="left">The B-tree split ratio for left-most nodes.</param>
        /// <param name="middle">The B-tree split ratio for right-most nodes
        /// and lone nodes.</param>
        /// <param name="right">The B-tree split ratio for all other nodes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_btree_ratios"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_btree_ratios
            (hid_t plist, ref double left, ref double middle, ref double right);

        /// <summary>
        /// Reads buffer settings.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier for the dataset transfer property
        /// list.</param>
        /// <param name="tconv">Address of the pointer to application-allocated
        /// type conversion buffer.</param>
        /// <param name="bkg">Address of the pointer to application-allocated
        /// background buffer.</param>
        /// <returns>Returns buffer size, in bytes, if successful; otherwise 0
        /// on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_buffer"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hsize_t get_buffer
            (hid_t plist, ref IntPtr tconv, ref IntPtr bkg);

        /// <summary>
        /// Queries the raw data chunk cache parameters.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier of the file access property list.</param>
        /// <param name="mdc_nelmts">UNUSED.</param>
        /// <param name="rdcc_nelmts">Number of elements (objects) in the raw
        /// data chunk cache.</param>
        /// <param name="rdcc_nbytes">Total size of the raw data chunk cache,
        /// in bytes.</param>
        /// <param name="rdcc_w0">Preemption policy.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_cache"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_cache
            (hid_t plist_id, ref int mdc_nelmts, ref size_t rdcc_nelmts, ref size_t rdcc_nbytes, ref double rdcc_w0);

        /// <summary>
        /// Retrieves the character encoding used to create a link or attribute
        /// name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Link creation or attribute creation property
        /// list identifier</param>
        /// <param name="encoding">String encoding character set</param>
        /// <returns>Returns a non-negative valule if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_char_encoding"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_char_encoding
            (hid_t plist_id, ref H5T.cset_t encoding);

        /// <summary>
        /// Retrieves the size of chunks for the raw data of a chunked layout
        /// dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier of property list to query.</param>
        /// <param name="max_ndims">Length of the <paramref name="dims"/>
        /// array.</param>
        /// <param name="dims">Array to store the chunk dimensions.</param>
        /// <returns>Returns chunk dimensionality if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A non-null array has fewer than <paramref name="max_ndims"/> elements.</exception>
        public static int get_chunk
            (hid_t plist_id, int max_ndims, hsize_t[]? dims)
        {
            // Native HDF5 writes up to max_ndims entries whenever an array is supplied.
            if (max_ndims < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(max_ndims));
            }

            if (dims != null && dims.Length < max_ndims)
            {
                throw new ArgumentException("The dims array must contain at least max_ndims elements.", nameof(dims));
            }

            fixed (hsize_t* dimsPtr = dims)
            {
                return get_chunk_native(plist_id, max_ndims, dimsPtr);
            }
        }

        /// <summary>Imports chunk dimension queries using a dimension pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_chunk"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial int get_chunk_native(hid_t plist_id, int max_ndims, hsize_t* dims);

        /// <summary>
        /// Retrieves the raw data chunk cache parameters.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl_id">Dataset access property list identifier.</param>
        /// <param name="rdcc_nslots">Number of chunk slots in the raw data
        /// chunk cache hash table.</param>
        /// <param name="rdcc_nbytes">Total size of the raw data chunk cache,
        /// in bytes.</param>
        /// <param name="rdcc_w0">Preemption policy.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_chunk_cache"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_chunk_cache
            (hid_t dapl_id, ref size_t rdcc_nslots, ref size_t rdcc_nbytes, ref double rdcc_w0);

        /// <summary>
        /// Retrieves the edge chunk option setting from a dataset creation
        /// property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">Dataset creation property list identifier.</param>
        /// <param name="opts">Edge chunk option flag.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_chunk_opts"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_chunk_opts
            (hid_t dcpl_id, ref uint opts);

        /// <summary>
        /// Returns the property list class identifier for a property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of property list to query.</param>
        /// <returns>Returns a property list class identifier if successful.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_class(hid_t plist);

        /// <summary>
        /// Retrieves the name of a class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="pcid">Identifier of the property class to query</param>
        /// <returns>If successful returns a pointer to an allocated string
        /// containing the class name; <code>NULL</code> if unsuccessful.</returns>
        /// <remarks>The pointer to the name must be freed by the user after
        /// each successful call.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_class_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr get_class_name(hid_t pcid);

        /// <summary>
        /// Retrieves the parent class of a property class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="pcid">Identifier of the property class to query</param>
        /// <returns>If successful, returns a valid parent class object
        /// identifier; returns a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_class_parent"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_class_parent(hid_t pcid);

        /// <summary>
        /// Retrieves the properties to be used when an object is copied.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocp_plist_id">Object copy property list identifier</param>
        /// <param name="copy_options">Copy option(s) set in the object copy
        /// property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_copy_object"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_copy_object
            (hid_t ocp_plist_id, ref uint copy_options);

        /// <summary>
        /// Gets information about the write tracking feature used by the core VFD.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="is_enabled">Whether the feature is enabled.</param>
        /// <param name="page_size">Size, in bytes, of write aggregation pages.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_core_write_tracking"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_core_write_tracking
            (hid_t fapl_id, ref hbool_t is_enabled, ref size_t page_size);

        /// <summary>
        /// Determines whether property is set to enable creating missing
        /// intermediate groups.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lcpl_id">Link creation property list identifier</param>
        /// <param name="crt_intermed_group">Flag specifying whether to create
        /// intermediate groups upon creation of an object</param>
        /// <returns>Returns a non-negative valule if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_create_intermediate_group"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_create_intermediate_group
            (hid_t lcpl_id, ref uint crt_intermed_group);

        /// <summary>
        /// Retrieves a data transform expression.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier of the property list or class</param>
        /// <param name="expression">Pointer to memory where the transform
        /// expression will be copied</param>
        /// <param name="size">Number of bytes of the transform expression to
        /// copy to</param>
        /// <returns>If successful, returns the size of the transform expression.
        /// Otherwise returns a negative value.</returns>
        public static ssize_t get_data_transform(hid_t plist_id, StringBuilder? expression, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(expression, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_data_transform_utf8(plist_id, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, expression);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Pget_data_transform</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_data_transform"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_data_transform_utf8(hid_t plist_id, byte* buffer, size_t size);

        /// <summary>
        /// Retrieves the setting for whether or not a file will create minimized dataset object headers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier</param>
        /// <param name="minimize">Flag indicating whether the library will or will not
        /// create minimized dataset object headers</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_dset_no_attrs_hint"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_dset_no_attrs_hint(hid_t plist_id, ref hbool_t minimize);

        /// <summary>
        /// Returns low-lever driver identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">File access or data transfer property list
        /// identifier.</param>
        /// <returns>Returns a valid low-level driver identifier if successful.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_driver"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_driver(hid_t plist_id);

        /// <summary>
        /// Returns a pointer to file driver information.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">File access or data transfer property list
        /// identifier.</param>
        /// <returns>Returns a pointer to a struct containing low-level driver
        /// information. Otherwise returns <code>NULL</code>.</returns>
        /// <remarks><code>NULL</code> is also returned if no driver-specific
        /// properties have been registered. No error is pushed on the stack
        /// in this case.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_driver_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr get_driver_info(hid_t plist_id);

        /// <summary>
        /// Determines whether error-detection is enabled for dataset reads.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Dataset transfer property list identifier.</param>
        /// <returns>Returns <code>H5Z_ENABLE_EDC</code> or
        /// <code>H5Z_DISABLE_EDC</code>  if successful; otherwise returns a
        /// negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_edc_check"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial H5Z.EDC_t get_edc_check(hid_t plist);

        /// <summary>
        /// Retrieves the prefix for external raw data storage files as set in
        /// the dataset access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl">Dataset access property list identifier.</param>
        /// <param name="prefix">Dataset external storage prefix.</param>
        /// <param name="size">Size of prefix buffer in bytes.</param>
        /// <returns>Returns the size of <paramref name="prefix"/> and the
        /// prefix string will be stored in <paramref name="prefix"/> if
        /// successful. Otherwise returns a negative value and the contents of
        /// <paramref name="prefix"/> will be undefined.</returns>
        public static ssize_t get_efile_prefix(hid_t dapl, byte[]? prefix, size_t size)
        {
            if (size.ToInt64() < 0 || prefix != null && size.ToInt64() > prefix.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            return get_efile_prefix_array_native(dapl, size == IntPtr.Zero ? null : prefix, size);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_efile_prefix"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial ssize_t get_efile_prefix_array_native(hid_t dapl, byte[]? prefix, size_t size);

        /// <summary>
        /// Retrieves the external link traversal file access flag from the
        /// specified link access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <param name="flags">File access flag for link traversal.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_elink_acc_flags"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_elink_acc_flags
            (hid_t lapl_id, ref uint flags);

        /// <summary>
        /// Retrieves the external link traversal callback function from the
        /// specified link access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <param name="func">User-defined external link traversal callback
        /// function.</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_elink_cb(hid_t lapl_id, ref H5L.elink_traverse_t? func, ref IntPtr op_data)
        {
            // Callback outputs are borrowed; convert them only after native success.
            var result = get_elink_cb_native(lapl_id, out var funcPointer, ref op_data);

            if (result >= 0)
            {
                func = funcPointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5L.elink_traverse_t>(funcPointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_elink_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_elink_cb_native(hid_t lapl_id, out IntPtr func, ref IntPtr op_data);

        /// <summary>
        /// Retrieves the file access property list identifier associated with
        /// the link access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_elink_fapl"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_elink_fapl(hid_t lapl_id);

        /// <summary>
        /// Retrieves the size of the external link open file cache.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="efc_size">External link open file cache size in number
        /// of files.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_elink_file_cache_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_elink_file_cache_size
            (hid_t fapl_id, ref uint efc_size);

        /// <summary>
        /// Retrieves prefix applied to external link paths.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <param name="prefix">Prefix applied to external link paths</param>
        /// <param name="size">Size of prefix, including null terminator</param>
        /// <returns>If successful, returns a non-negative value specifying the
        /// size in bytes of the prefix without the <code>NULL</code>
        /// terminator; otherwise returns a negative value.</returns>
        public static ssize_t get_elink_prefix(hid_t lapl_id, byte[]? prefix, size_t size)
        {
            if (size.ToInt64() < 0 || prefix != null && size.ToInt64() > prefix.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            return get_elink_prefix_array_native(lapl_id, size == IntPtr.Zero ? null : prefix, size);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_elink_prefix"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial ssize_t get_elink_prefix_array_native(hid_t lapl_id, byte[]? prefix, size_t size);

        /// <summary>
        /// Queries data required to estimate required local heap or object
        /// header size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="est_num_entries">Estimated number of links to be
        /// inserted into group</param>
        /// <param name="est_name_len">Estimated average length of link names</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_est_link_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_est_link_info
            (hid_t gcpl_id, ref uint est_num_entries, ref uint est_name_len);

        /// <summary>
        /// Returns information about an external file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of a dataset creation property list.</param>
        /// <param name="idx">External file index.</param>
        /// <param name="name_size">Maximum length of <paramref name="name"/>
        /// array.</param>
        /// <param name="name">Name of the external file.</param>
        /// <param name="offset">Pointer to a location to return an offset
        /// value.</param>
        /// <param name="size">Pointer to a location to return the size of the
        /// external file data.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_external(hid_t plist, uint idx, size_t name_size, byte[]? name, ref off_t offset, ref hsize_t size)
        {
            if (name_size.ToInt64() < 0 || name != null && name_size.ToInt64() > name.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(name_size));
            }

            return get_external_array_native(plist, idx, name_size, name, ref offset, ref size);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_external"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_external_array_native(hid_t plist, uint idx, size_t name_size, byte[]? name, ref off_t offset, ref hsize_t size);

        /// <summary>
        /// Returns the number of external files for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of a dataset creation property list.</param>
        /// <returns>Returns the number of external files if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_external_count"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_external_count(hid_t plist);

        /// <summary>
        /// Retrieves a data offset from the file access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="offset">Offset in bytes within the HDF5 file.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_family_offset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_family_offset
            (hid_t fapl_id, ref hsize_t offset);

        /// <summary>
        /// Queries core file driver properties.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="increment">Size, in bytes, of memory increments.</param>
        /// <param name="backing_store">Boolean flag indicating whether to
        /// write the file contents to disk when the file is closed.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_fapl_core"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_fapl_core
            (hid_t fapl_id, ref size_t increment, ref hbool_t backing_store);

#if NETSTANDARD2_0
        /// <summary>
        /// Invokes the optional direct-I/O property getter when legacy delegate marshalling is active.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate herr_t get_fapl_direct_delegate(hid_t fapl_id, ref size_t alignment, ref size_t block_size, ref size_t cbuf_size);
#endif

        /// <summary>
        /// Gets the direct-I/O alignment settings from a file-access property list.
        /// </summary>
        /// <param name="fapl_id">The file-access property-list identifier.</param>
        /// <param name="alignment">The required memory alignment in bytes.</param>
        /// <param name="block_size">The filesystem block size in bytes.</param>
        /// <param name="cbuf_size">The conversion buffer size in bytes.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The loaded native library does not provide this driver.</exception>
        public static herr_t get_fapl_direct(hid_t fapl_id, ref size_t alignment, ref size_t block_size, ref size_t cbuf_size)
        {
#if NETSTANDARD2_0
            return NativeDependencies.GetOptionalFunction<get_fapl_direct_delegate>("H5Pget_fapl_direct", ref H5Pget_fapl_directCache)(fapl_id, ref alignment, ref block_size, ref cbuf_size);
#else
            var function = (delegate* unmanaged[Cdecl]<hid_t, size_t*, size_t*, size_t*, herr_t>)NativeDependencies.GetOptionalExport("H5Pget_fapl_direct", ref H5Pget_fapl_directCache);

            fixed (size_t* alignmentPtr = &alignment, blockSizePtr = &block_size, cbufSizePtr = &cbuf_size)
            {
                return function(fapl_id, alignmentPtr, blockSizePtr, cbufSizePtr);
            }
#endif
        }

        /// <summary>
        /// Returns file access property list information.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="memb_size">Size in bytes of each file member.</param>
        /// <param name="memb_fapl_id">Identifier of file access property list
        /// for each family member.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_fapl_family"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_fapl_family
            (hid_t fapl_id, ref hsize_t memb_size, ref hid_t memb_fapl_id);

        /// <summary>
        /// Returns the file close degree.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="fc_degree"> Pointer to a location to which to return
        /// the file close degree property, the value of
        /// <code>fc_degree</code>.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_fclose_degree"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_fclose_degree
            (hid_t fapl_id, ref H5F.close_degree_t fc_degree);

        /// <summary>
        /// Retrieves a copy of the file image designated as the initial
        /// content and structure of a file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="buf_ptr_ptr">On input, <code>NULL</code> or a pointer
        /// to a pointer to a buffer that contains the file image.</param>
        /// <param name="buf_len_ptr">On input, <code>NULL</code> or a pointer
        /// to a buffer specifying the required size of the buffer to hold the
        /// file image.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_file_image"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_file_image
            (hid_t fapl_id, ref IntPtr buf_ptr_ptr, ref size_t buf_len_ptr);

        /// <summary>
        /// Retrieves callback routines for working with file images.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="callbacks_ptr">Pointer to the instance of the
        /// <code>H5FD.file_image_callbacks_t</code> struct in which the
        /// callback routines are to be returned.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Struct fields must be initialized to <code>NULL</code>
        /// before the call is made.</remarks>
        public static herr_t get_file_image_callbacks
            (hid_t fapl_id, ref H5FD.file_image_callbacks_t callbacks_ptr)
        {
            var native = default(H5FD.NativeCallbacks);
            var result = get_file_image_callbacks_native(fapl_id, ref native);

            if (result >= 0)
            {
                callbacks_ptr = new H5FD.file_image_callbacks_t
                {
                    image_malloc = native.image_malloc == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5FD.image_malloc_t>(native.image_malloc),
                    image_memcpy = native.image_memcpy == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5FD.image_memcpy_t>(native.image_memcpy),
                    image_realloc = native.image_realloc == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5FD.image_realloc_t>(native.image_realloc),
                    image_free = native.image_free == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5FD.image_free_t>(native.image_free),
                    udata_copy = native.udata_copy == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5FD.udata_copy_t>(native.udata_copy),
                    udata_free = native.udata_free == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5FD.udata_free_t>(native.udata_free),
                    udata = native.udata
                };
            }

            return result;
        }

        /// <summary>
        /// Invokes the native <c>H5Pget_file_image_callbacks</c> entry point using a blittable callback table.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_file_image_callbacks"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_file_image_callbacks_native
            (hid_t fapl_id, ref H5FD.NativeCallbacks callbacks_ptr);

        /// <summary>
        /// Retrieves the file space management strategy and/or free-space
        /// section threshold for an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl">The file creation property list identifier.</param>
        /// <param name="strategy">The current file space management strategy
        /// in use for the file.</param>
        /// <param name="threshold">The current free-space section threshold.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_file_space"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_file_space
            (hid_t fcpl, ref H5F.file_space_type_t strategy, ref hsize_t threshold);

        /// <summary>
        /// Retrieves the file space page size for a file creation property
        /// list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl">The file creation property list identifier.</param>
        ///
        /// <param name="fsp_size">File space page size</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_file_space_page_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_file_space_page_size
            (hid_t fcpl, ref hsize_t fsp_size);

        /// <summary>
        /// Retrieves the file space handling strategy, persisting free-space
        /// condition and threshold value for a file creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl">The file creation property list identifier.</param>
        /// <param name="strategy">The current file space management strategy
        /// in use for the file.</param>
        /// <param name="persist">The boolean value indicating whether free
        /// space is persistent or not.</param>
        /// <param name="threshold">The free-space section size threshold value.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_file_space_strategy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_file_space_strategy(hid_t fcpl, ref H5F.fspace_strategy_t strategy, ref hbool_t persist, ref hsize_t threshold);

        /// <summary>
        /// Retrieves the time when fill value are written to a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="fill_time">Setting for the timing of writing fill
        /// values to the dataset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_fill_time"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_fill_time
            (hid_t plist_id, ref H5D.fill_time_t fill_time);

        /// <summary>
        /// Retrieves a dataset fill value.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="type_id">Datatype identifier for the value passed via
        /// <code>value</code>.</param>
        /// <param name="value">Pointer to buffer to contain the returned fill
        /// value.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_fill_value"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_fill_value
            (hid_t plist_id, hid_t type_id, IntPtr value);

        /// <summary>
        /// Returns information about a filter in a pipeline.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <param name="idx">Sequence number within the filter pipeline of the
        /// filter for which information is sought.</param>
        /// <param name="flags">Bit vector specifying certain general
        /// properties of the filter.</param>
        /// <param name="cd_nelmts">Number of elements in
        /// <paramref name="cd_values"/>.</param>
        /// <param name="cd_values">Auxiliary data for the filter.</param>
        /// <param name="namelen">Capacity in UTF-8 bytes of
        /// <paramref name="name"/>.</param>
        /// <param name="name">Name of the filter.</param>
        /// <param name="filter_config">Bit field.</param>
        /// <returns>Returns the filter identifier if successful. Otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A supplied buffer is smaller than its stated capacity.</exception>
        public static H5Z.filter_t get_filter
            (hid_t plist_id, uint idx, ref uint flags, ref size_t cd_nelmts, uint[]? cd_values, size_t namelen, byte[]? name, ref uint filter_config)
        {
            ValidateFilterCapacity(name, namelen, nameof(name));
            ValidateFilterCapacity(cd_values, cd_nelmts, nameof(cd_values));

            return get_filter_native(plist_id, idx, ref flags, ref cd_nelmts, cd_values, namelen, name, ref filter_config);
        }

        /// <summary>Queries the native filter after validating managed output buffers.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_filter2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial H5Z.filter_t get_filter_native
            (hid_t plist_id, uint idx, ref uint flags, ref size_t cd_nelmts, uint[]? cd_values, size_t namelen, byte[]? name, ref uint filter_config);

        /// <summary>
        /// Returns information about a filter in a pipeline.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <param name="filter">Sequence number within the filter pipeline of the
        /// filter for which information is sought.</param>
        /// <param name="flags">Bit vector specifying certain general
        /// properties of the filter.</param>
        /// <param name="cd_nelmts">Number of elements in
        /// <paramref name="cd_values"/>.</param>
        /// <param name="cd_values">Auxiliary data for the filter.</param>
        /// <param name="namelen">Capacity in UTF-8 bytes of
        /// <paramref name="name"/>.</param>
        /// <param name="name">Name of the filter.</param>
        /// <param name="filter_config">Bit field.</param>
        /// <returns>Returns the filter identifier if successful. Otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A supplied buffer is smaller than its stated capacity.</exception>
        public static H5Z.filter_t get_filter2(hid_t plist_id, uint filter, ref uint flags, ref hsize_t cd_nelmts, uint* cd_values, size_t namelen, byte[]? name, ref uint filter_config)
        {
            ValidateFilterCapacity(name, namelen, nameof(name));

            return get_filter2_native(plist_id, filter, ref flags, ref cd_nelmts, cd_values, namelen, name, ref filter_config);
        }

        /// <summary>Queries the native filter after validating managed output buffers.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_filter2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial H5Z.filter_t get_filter2_native(hid_t plist_id, uint filter, ref uint flags, ref hsize_t cd_nelmts, uint* cd_values, size_t namelen, byte[]? name, ref uint filter_config);

        /// <summary>
        /// Returns information about the specified filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <param name="filter_id">Filter identifier.</param>
        /// <param name="flags">Bit vector specifying certain general
        /// properties of the filter.</param>
        /// <param name="cd_nelmts">Number of elements in
        /// <paramref name="cd_values"/>.</param>
        /// <param name="cd_values">Auxiliary data for the filter.</param>
        /// <param name="namelen">Capacity in UTF-8 bytes of
        /// <paramref name="name"/>.</param>
        /// <param name="name">Name of the filter.</param>
        /// <param name="filter_config">Bit field.</param>
        /// <returns>Returns the filter identifier if successful. Otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A supplied buffer is smaller than its stated capacity.</exception>
        public static herr_t get_filter_by_id
            (hid_t plist_id, H5Z.filter_t filter_id, ref uint flags, ref size_t cd_nelmts, uint[]? cd_values, size_t namelen, byte[]? name, ref uint filter_config)
        {
            ValidateFilterCapacity(name, namelen, nameof(name));
            ValidateFilterCapacity(cd_values, cd_nelmts, nameof(cd_values));

            return get_filter_by_id_native(plist_id, filter_id, ref flags, ref cd_nelmts, cd_values, namelen, name, ref filter_config);
        }

        /// <summary>Queries the native filter after validating managed output buffers.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_filter_by_id2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_filter_by_id_native
            (hid_t plist_id, H5Z.filter_t filter_id, ref uint flags, ref size_t cd_nelmts, uint[]? cd_values, size_t namelen, byte[]? name, ref uint filter_config);

        /// <summary>Checks an optional managed buffer against the native element count.</summary>
        private static void ValidateFilterCapacity(Array? buffer, IntPtr capacity, string parameter)
        {
            if (buffer != null && (ulong)capacity.ToInt64() > (ulong)buffer.LongLength)
            {
                throw new ArgumentException("The buffer is smaller than the requested capacity.", parameter);
            }
        }

        /// <summary>
        /// Returns garbage collecting references setting.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">File access property list identifier.</param>
        /// <param name="gc_ref">Flag returning the state of reference garbage
        /// collection. A returned value of 1 indicates that garbage collection
        /// is on while 0 indicates that garbage collection is off.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_gc_references"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_gc_references
            (hid_t plist, ref uint gc_ref);

        /// <summary>
        /// Retrieves number of I/O vectors to be read/written in hyperslab I/O.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dxpl_id">Dataset transfer property list identifier.</param>
        /// <param name="vector_size">Number of I/O vectors to accumulate in
        /// memory for I/O operations.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_hyper_vector_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_hyper_vector_size
            (hid_t dxpl_id, ref size_t vector_size);

        /// <summary>
        /// Queries the 1/2 rank of an indexed storage B-tree.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier</param>
        /// <param name="ik">Pointer to location to return the chunked storage
        /// B-tree 1/2 rank</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_istore_k"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_istore_k
            (hid_t fcpl_id, ref uint ik);

        /// <summary>
        /// Returns the layout of the raw data for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier for property list to query.</param>
        /// <returns>Returns the layout type (a non-negative value) of a
        /// dataset creation property list if successful. Otherwise, returns a
        /// negative value indicating failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_layout"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial H5D.layout_t get_layout(hid_t plist);

        /// <summary>
        /// Retrieves library version bounds settings that indirectly control
        /// the format versions used when creating objects.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="libver_low">The earliest version of the library that
        /// will be used for writing objects.</param>
        /// <param name="libver_high">The latest version of the library that
        /// will be used for writing objects.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_libver_bounds"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_libver_bounds
            (hid_t fapl_id, ref H5F.libver_t libver_low, ref H5F.libver_t libver_high);

        /// <summary>
        /// Queries whether link creation order is tracked and/or indexed in a
        /// group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="crt_order_flags">Creation order flag(s)</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_link_creation_order"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_link_creation_order
            (hid_t gcpl_id, ref uint crt_order_flags);

        /// <summary>
        /// Queries the settings for conversion between compact and dense
        /// groups.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="max_compact">Maximum number of links for compact
        /// storage</param>
        /// <param name="min_dense">Minimum number of links for dense storage</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_link_phase_change"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_link_phase_change
            (hid_t gcpl_id, ref uint max_compact, ref uint min_dense);

        /// <summary>
        /// Retrieves the anticipated size of the local heap for original-style
        /// groups.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="size_hint">Anticipated size of local heap</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_local_heap_size_hint"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_local_heap_size_hint
            (hid_t gcpl_id, ref size_t size_hint);

        /// <summary>
        /// Retrieves the callback function from the specified object copy
        /// property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpypl_id">Object copy property list identifier</param>
        /// <param name="func">User-defined callback function</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_mcdt_search_cb(hid_t ocpypl_id, ref H5O.mcdt_search_cb_t? func, ref IntPtr op_data)
        {
            // Callback outputs are borrowed; convert them only after native success.
            var result = get_mcdt_search_cb_native(ocpypl_id, out var funcPointer, ref op_data);

            if (result >= 0)
            {
                func = funcPointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5O.mcdt_search_cb_t>(funcPointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_mcdt_search_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_mcdt_search_cb_native(hid_t ocpypl_id, out IntPtr func, ref IntPtr op_data);

        /// <summary>
        /// Get the current initial metadata cache configuration from the
        /// indicated File Access Property List.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier of the file access property list.</param>
        /// <param name="config_ptr">Reference to the instance of
        /// <code>H5AC.cache_config_t</code> in which the current metadata
        /// cache configuration is to be reported.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_mdc_config"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_config
            (hid_t plist_id, ref H5AC.cache_config_t config_ptr);

        /// <summary>
        /// Retrieves the metadata cache image configuration values for a file
        /// access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">Identifier of the file access property list.</param>
        /// <param name="config_ptr">Reference to the instance of
        /// <code>H5AC.cache_image_config_t</code> in which the current metadata
        /// cache image configuration is to be reported.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_mdc_image_config"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_mdc_image_config
            (hid_t fapl_id, ref H5AC.cache_image_config_t config_ptr);

        /// <summary>
        /// Gets metadata cache logging options.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="is_enabled">Whether logging is enabled.</param>
        /// <param name="location">Log file location.</param>
        /// <param name="location_size">Size in bytes of the location string.</param>
        /// <param name="start_on_access">Whether the logging begins as soon as
        /// the file is opened or created.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static herr_t get_mdc_log_options(hid_t fapl_id, ref hbool_t is_enabled, StringBuilder? location,
            ref size_t location_size, ref hbool_t start_on_access)
        {
            if (location != null && location_size.ToInt64() < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(location_size));
            }

            byte enabled = 0, start = 0;
            var required = IntPtr.Zero;
            var status = get_mdc_log_options_utf8(fapl_id, ref enabled, null, ref required, ref start);
            if (status < 0) return status;

            if (location != null && required != IntPtr.Zero && location_size != IntPtr.Zero)
            {
                // The native copy length is an input and the returned full length is an output.
                var copySize = new IntPtr(Math.Min(location_size.ToInt64(), required.ToInt64()));
                using (var scratch = Utf8Buffer.Rent(location, copySize))
                    fixed (byte* buffer = scratch.Buffer)
                    {
                        status = get_mdc_log_options_utf8(fapl_id, ref enabled, buffer, ref copySize, ref start);
                        if (status < 0) return status;

                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, location);
                        required = copySize;
                    }
            }
            else
            {
                location?.Clear();
            }

            is_enabled = enabled;
            start_on_access = start;
            location_size = required;

            return status;
        }

        /// <summary>
        /// Invokes the native <c>H5Pget_mdc_log_options</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_mdc_log_options"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t get_mdc_log_options_utf8(hid_t fapl_id, ref hbool_t is_enabled, byte* buffer, ref size_t location_size, ref hbool_t start_on_access);

        /// <summary>
        /// Returns the current metadata block size setting.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="size">Minimum size, in bytes, of metadata block
        /// allocations.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_meta_block_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_meta_block_size
            (hid_t fapl_id, ref hsize_t size);

        /// <summary>
        /// Retrieves the number of read attempts from a file access property
        /// list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl">Identifier for a file access property list.</param>
        /// <param name="attempts"> The number of read attempts.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_metadata_read_attempts"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_metadata_read_attempts
            (hid_t fapl, ref uint attempts);

        /// <summary>
        /// Returns the number of filters in the pipeline.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Property list identifier.</param>
        /// <returns>Returns the number of filters in the pipeline if
        /// successful; otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_nfilters"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_nfilters(hid_t plist);

        /// <summary>
        /// Retrieves the maximum number of link traversals.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">File access property list identifier</param>
        /// <param name="nlinks">Maximum number of links to traverse</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_nlinks"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_nlinks
            (hid_t lapl_id, ref size_t nlinks);

        /// <summary>
        /// Queries the number of properties in a property list or class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier for property object to query</param>
        /// <param name="nprops">Number of properties in object</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_nprops"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_nprops
            (hid_t plist_id, ref size_t nprops);

        /// <summary>
        /// Determines whether times associated with an object are being recorded.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpl_id">Object creation property list identifier</param>
        /// <param name="track_times">Boolean value, 1 or 0, specifying whether
        /// object times are being recorded</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_obj_track_times"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_obj_track_times
            (hid_t ocpl_id, ref hbool_t track_times);

        /// <summary>
        /// Retrieves the object flush property values from the file access
        /// property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">Identifier for a file access property list.</param>
        /// <param name="func">The user-defined callback function.</param>
        /// <param name="udata">The user-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_object_flush_cb(hid_t fapl_id, ref H5F.flush_cb_t? func, ref IntPtr udata)
        {
            // Callback outputs are borrowed; convert them only after native success.
            var result = get_object_flush_cb_native(fapl_id, out var funcPointer, ref udata);

            if (result >= 0)
            {
                func = funcPointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5F.flush_cb_t>(funcPointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_object_flush_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_object_flush_cb_native(hid_t fapl_id, out IntPtr func, ref IntPtr udata);

        /// <summary>
        /// Retrieves the maximum size for the page buffer and the minimum
        /// percentage for metadata and raw data pages.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="buf_size">Maximum size, in bytes, of the page buffer</param>
        /// <param name="min_meta_perc">Minimum metadata percentage to keep in
        /// the page buffer before allowing pages containing metadata to be
        /// evicted</param>
        /// <param name="min_raw_perc">Minimum raw data percentage to keep in
        /// the page buffer before allowing pages containing raw data to be
        /// evicted</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_page_buffer_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_page_buffer_size
            (hid_t fapl_id, ref IntPtr buf_size, ref uint min_meta_perc, ref uint min_raw_perc);

        /// <summary>
        /// Retrieves the configuration settings for a shared message index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier.</param>
        /// <param name="index_num">Index being configured.</param>
        /// <param name="mesg_type_flags">Types of messages that may be stored
        /// in this index.</param>
        /// <param name="min_mesg_size">Minimum message size.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_shared_mesg_index"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_shared_mesg_index
            (hid_t fcpl_id, uint index_num, ref uint mesg_type_flags, ref uint min_mesg_size);

        /// <summary>
        /// Retrieves number of shared object header message indexes in file
        /// creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list</param>
        /// <param name="nindexes">Number of shared object header message
        /// indexes available in files created with this property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_shared_mesg_nindexes"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_shared_mesg_nindexes
            (hid_t fcpl_id, ref uint nindexes);

        /// <summary>
        /// Retrieves shared object header message phase change information.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier</param>
        /// <param name="max_list">Threshold above which storage of a shared
        /// object header message index shifts from list to B-tree</param>
        /// <param name="min_btree">Threshold below which storage of a shared
        /// object header message index reverts to list format</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_shared_mesg_phase_change"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_shared_mesg_phase_change
            (hid_t fcpl_id, ref uint max_list, ref uint min_btree);

        /// <summary>
        /// Returns maximum data sieve buffer size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="size">Maximum size, in bytes, of data sieve buffer.</param>
        /// <returns>Returns a non-negative value if successful.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_sieve_buf_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_sieve_buf_size
            (hid_t fapl_id, ref size_t size);

        /// <summary>
        /// Queries the size of a property value in bytes.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="id">Identifier of property object to query</param>
        /// <param name="name">Name of property to query</param>
        /// <param name="size">Size of property in bytes</param>
        /// <returns>Returns a non-negative value if successful.
        /// Otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_size", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_size
            (hid_t id, string name, ref size_t size);

        /// <summary>
        /// Retrieves the size of the offsets and lengths used in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of property list to query.</param>
        /// <param name="sizeof_addr">Pointer to location to return offset size
        /// in bytes.</param>
        /// <param name="sizeof_size">Pointer to location to return length size
        /// in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_sizes"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_sizes
            (hid_t plist, ref size_t sizeof_addr, ref size_t sizeof_size);

        /// <summary>
        /// Retrieves the current small data block size setting.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="size">Maximum size, in bytes, of the small data block.</param>
        /// <returns>Returns a non-negative value if successful; otherwise a
        /// negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_small_data_block_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_small_data_block_size
            (hid_t fapl_id, ref hsize_t size);

        /// <summary>
        /// Retrieves the size of the symbol table B-tree 1/2 rank and the
        /// symbol table leaf node 1/2 size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier</param>
        /// <param name="ik">Pointer to location to return the symbol table's
        /// B-tree 1/2 rank </param>
        /// <param name="lk">Pointer to location to return the symbol table's
        /// leaf node 1/2 size</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_sym_k"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_sym_k
            (hid_t fcpl_id, ref uint ik, ref uint lk);

        /// <summary>
        /// Gets user-defined datatype conversion callback function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Dataset transfer property list identifier.</param>
        /// <param name="func">User-defined type conversion callback function.</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_type_conv_cb(hid_t plist, ref H5T.conv_except_func_t? func, ref IntPtr op_data)
        {
            // Callback outputs are borrowed; convert them only after native success.
            var result = get_type_conv_cb_native(plist, out var funcPointer, ref op_data);

            if (result >= 0)
            {
                func = funcPointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5T.conv_except_func_t>(funcPointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_type_conv_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_type_conv_cb_native(hid_t plist, out IntPtr func, ref IntPtr op_data);

        /// <summary>
        /// Retrieves the size of a user block.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier for property list to query.</param>
        /// <param name="size">Pointer to location to return user-block size.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_userblock"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_userblock
            (hid_t plist, ref hsize_t size);

        /// <summary>
        /// Retrieves the version information of various objects for a file
        /// creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of the file creation property list.</param>
        /// <param name="super">Pointer to location to return super block
        /// version number.</param>
        /// <param name="freelist">Pointer to location to return global
        /// freelist version number.</param>
        /// <param name="stab">Pointer to location to return symbol table
        /// version number.</param>
        /// <param name="shhdr">Pointer to location to return shared object
        /// header version number.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_version"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_version
            (hid_t plist, ref uint super, ref uint freelist, ref uint stab, ref uint shhdr);

        /// <summary>
        /// Gets the number of mappings for the virtual dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the virtual dataset
        /// creation property list.</param>
        /// <param name="count">The number of mappings.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_count"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_virtual_count
            (hid_t dcpl_id, ref size_t count);

        /// <summary>
        /// Gets the name of a source dataset used in the mapping.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the virtual dataset
        /// creation property list.</param>
        /// <param name="index">Mapping index.</param>
        /// <param name="name">A buffer containing the name of the source
        /// dataset.</param>
        /// <param name="size">The size, in bytes, of the <paramref name="name"/>
        /// buffer.</param>
        /// <returns>Returns the length of the dataset name if successful;
        /// otherwise returns a negative value.</returns>
        public static ssize_t get_virtual_dsetname(hid_t dcpl_id, size_t index, byte[]? name, size_t size)
        {
            if (size.ToInt64() < 0 || name != null && size.ToInt64() > name.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            return get_virtual_dsetname_array_native(dcpl_id, index, name, size);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_dsetname"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial ssize_t get_virtual_dsetname_array_native(hid_t dcpl_id, size_t index, byte[]? name, size_t size);

        /// <summary>
        /// Gets the name of a source dataset used in the mapping.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the virtual dataset
        /// creation property list.</param>
        /// <param name="index">Mapping index.</param>
        /// <param name="name">A buffer containing the name of the source
        /// dataset.</param>
        /// <param name="size">The size, in bytes, of the <paramref name="name"/>
        /// buffer.</param>
        /// <returns>Returns the length of the dataset name if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static ssize_t get_virtual_dsetname(hid_t dcpl_id, size_t index, StringBuilder? name, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_virtual_dsetname_utf8(dcpl_id, index, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Pget_virtual_dsetname</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_dsetname"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_virtual_dsetname_utf8(hid_t dcpl_id, size_t index, byte* buffer, size_t size);

        /// <summary>
        /// Gets the filename of a source dataset used in the mapping.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the virtual dataset
        /// creation property list.</param>
        /// <param name="index">Mapping index.</param>
        /// <param name="name">A buffer containing the name of the file
        /// containing the source dataset.</param>
        /// <param name="size">The size, in bytes, of the name buffer.</param>
        /// <returns>Returns the length of the dataset name if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static ssize_t get_virtual_filename(hid_t dcpl_id, size_t index, StringBuilder? name, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_virtual_filename_utf8(dcpl_id, index, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Pget_virtual_filename</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_filename"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_virtual_filename_utf8(hid_t dcpl_id, size_t index, byte* buffer, size_t size);

        /// <summary>
        /// Retrieves prefix applied to VDS source file paths
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl">Dataset access property list identifier.</param>
        /// <param name="prefix">Prefix applied to VDS source file paths.</param>
        /// <param name="size">Size of prefix buffer (including null terminator) in bytes.</param>
        /// <returns>Returns the size of <paramref name="prefix"/> and the
        /// prefix string will be stored in <paramref name="prefix"/> if
        /// successful. Otherwise returns a negative value and the contents of
        /// <paramref name="prefix"/> will be undefined.</returns>
        public static ssize_t get_virtual_prefix(hid_t dapl, StringBuilder? prefix, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(prefix, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_virtual_prefix_utf8(dapl, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, prefix);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Pget_virtual_prefix</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_prefix"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_virtual_prefix_utf8(hid_t dapl, byte* buffer, size_t size);

        /// <summary>
        /// Returns the maximum number of missing source files and/or datasets
        /// with the printf-style names when getting the extent for an
        /// unlimited virtual dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset access property list identifier for
        /// the virtual dataset</param>
        /// <param name="gap_size">Maximum number of the files and/or datasets
        /// allowed to be missing for determining the extent of an unlimited
        /// virtual dataset with printf-style mappings.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_printf_gap"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_virtual_printf_gap
            (hid_t plist_id, ref hsize_t gap_size);

        /// <summary>
        /// Gets a dataspace identifier for the selection within the source
        /// dataset used in the mapping.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the virtual dataset
        /// creation property list.</param>
        /// <param name="index">Mapping index.</param>
        /// <returns>Returns a valid dataspace identifier if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_srcspace"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_virtual_srcspace
            (hid_t dcpl_id, size_t index);

        /// <summary>
        /// Retrieves the view of a virtual dataset accessed with
        /// <paramref name="dapl_id"/>.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl_id">Dataset access property list identifier for
        /// the virtual dataset</param>
        /// <param name="view">The flag specifying the view of the virtual
        /// dataset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_view"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_virtual_view
            (hid_t dapl_id, ref H5D.vds_view_t view);

        /// <summary>
        /// Gets a dataspace identifier for the selection within the virtual
        /// dataset used in the mapping.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the virtual dataset
        /// creation property list.</param>
        /// <param name="index">Mapping index.</param>
        /// <returns>Returns a valid dataspace identifier if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_virtual_vspace"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_virtual_vspace
            (hid_t dcpl_id, size_t index);

        /// <summary>
        /// Gets the memory manager for variable-length datatype allocation in
        /// <code>H5D.read</code> and <code>H5D.vlen_reclaim</code>.
        /// </summary>
        /// <param name="plist">Identifier for the dataset transfer property
        /// list.</param>
        /// <param name="alloc">User’s allocate routine, or <code>NULL</code>
        /// for system <code>malloc</code>.</param>
        /// <param name="alloc_info">Extra parameter for user’s allocation
        /// routine. Contents are ignored if preceding parameter is
        /// <code>NULL</code>.</param>
        /// <param name="free">User’s free routine, or <code>NULL</code>
        /// for system <code>free</code>.</param>
        /// <param name="free_info">Extra parameter for user’s free
        /// routine. Contents are ignored if preceding parameter is
        /// <code>NULL</code>.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t get_vlen_mem_manager(hid_t plist, ref H5MM.allocate_t? alloc, ref IntPtr alloc_info, ref H5MM.free_t? free, ref IntPtr free_info)
        {
            // Callback outputs are borrowed; convert them only after native success.
            var result = get_vlen_mem_manager_native(plist, out var allocPointer, ref alloc_info, out var freePointer, ref free_info);

            if (result >= 0)
            {
                alloc = allocPointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5MM.allocate_t>(allocPointer);
                free = freePointer == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<H5MM.free_t>(freePointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pget_vlen_mem_manager"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_vlen_mem_manager_native(hid_t plist, out IntPtr alloc, ref IntPtr alloc_info, out IntPtr free, ref IntPtr free_info);

        /// <summary>
        /// Registers a temporary property with a property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plid">Property list identifier to create temporary
        /// property within</param>
        /// <param name="name">Name of property to create</param>
        /// <param name="size">Size of property in bytes</param>
        /// <param name="value">Initial value for the property</param>
        /// <param name="set">Callback routine called before a new value is
        /// copied into the property's value</param>
        /// <param name="get">Callback routine called when a property value is
        /// retrieved from the property</param>
        /// <param name="delete">Callback routine called when a property is
        /// deleted from a property list</param>
        /// <param name="copy">Callback routine called when a property is
        /// copied from an existing property list</param>
        /// <param name="compare">Callback routine called when a property is
        /// compared with another property list</param>
        /// <param name="close">Callback routine called when a property list is
        /// being closed and the property value will be disposed of</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t insert(hid_t plid, string name, size_t size, IntPtr value, prp_set_func_t? set, prp_get_func_t? get, prp_delete_func_t? delete, prp_copy_func_t? copy, prp_compare_func_t? compare, prp_close_func_t? close)
        {
            CallbackRoots.ValidateLifetime(set);
            CallbackRoots.ValidateLifetime(get);
            CallbackRoots.ValidateLifetime(delete);
            CallbackRoots.ValidateLifetime(copy);
            CallbackRoots.ValidateLifetime(compare);
            CallbackRoots.ValidateLifetime(close);
            var result = insert_native(plid, name, size, value, set, get, delete, copy, compare, close);
            if (result >= 0)
            {
                CallbackRoots.Retain(set);
                CallbackRoots.Retain(get);
                CallbackRoots.Retain(delete);
                CallbackRoots.Retain(copy);
                CallbackRoots.Retain(compare);
                CallbackRoots.Retain(close);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pinsert2", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t insert_native(hid_t plid, string name, size_t size, IntPtr value, prp_set_func_t? set, prp_get_func_t? get, prp_delete_func_t? delete, prp_copy_func_t? copy, prp_compare_func_t? compare, prp_close_func_t? close);

        /// <summary>
        /// Determines whether a property list is a member of a class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Property list identifier</param>
        /// <param name="pclass">Property list class identifier</param>
        /// <returns>Returns a positive value if true or zero if false; returns
        /// a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pisa_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t isa_class(hid_t plist, hid_t pclass);

        /// <summary>
        /// Iterates over properties in a property class or list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="id">Identifier of property object to iterate over</param>
        /// <param name="idx">Index of the property to begin with</param>
        /// <param name="iter_func">Function pointer to function to be called
        /// with each property iterated over</param>
        /// <param name="iter_data">Pointer to iteration data from user</param>
        /// <returns>Returns the value of the last call to
        /// <code>iter_func</code> if it was non-zero; zero if all properties
        /// have been processed. Returns a negative value on failure.</returns>
        public static int iterate
            (hid_t id, ref int idx, iterate_t iter_func, IntPtr iter_data)
        {
            fixed (int* idxPtr = &idx)
            {
                return CallbackBridge.InvokeProp(iter_func, iter_data, (id, IdxPtr: (IntPtr)idxPtr),
                    static (s, cb, ctx) => iterate_native(s.id, ref *(int*)s.IdxPtr, cb, ctx));
            }
        }

        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Piterate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int iterate_native
            (hid_t id, ref int idx, IntPtr iter_func, IntPtr iter_data);

        /// <summary>
        /// Modifies a filter in the filter pipeline.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier</param>
        /// <param name="filter_id">Filter to be modified.</param>
        /// <param name="flags">Bit vector specifying certain general
        /// properties of the filter.</param>
        /// <param name="cd_nelmts">Number of elements in <code>cd_values</code>.</param>
        /// <param name="cd_values">Auxiliary data for the filter.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A non-null array has fewer than <paramref name="cd_nelmts"/> elements.</exception>
        public static herr_t modify_filter
            (hid_t plist_id, H5Z.filter_t filter_id, uint flags, size_t cd_nelmts, uint[]? cd_values)
        {
            if (cd_values != null && (ulong)cd_values.LongLength < (ulong)cd_nelmts.ToInt64())
            {
                throw new ArgumentException("The cd_values array must contain at least cd_nelmts elements.", nameof(cd_values));
            }

            fixed (uint* cdPtr = cd_values)
            {
                return modify_filter_native(plist_id, filter_id, flags, cd_nelmts, cdPtr);
            }
        }

        /// <summary>Imports filter modification using a client-data pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pmodify_filter"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t modify_filter_native(hid_t plist_id, H5Z.filter_t filter_id, uint flags, size_t cd_nelmts, uint* cd_values);

        /// <summary>
        /// Registers a permanent property with a property list class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="cls">Property list class to register permanent property within</param>
        /// <param name="name">Name of property to register</param>
        /// <param name="size">Size of property in bytes</param>
        /// <param name="default_value">Default value for property in newly
        /// created property lists</param>
        /// <param name="create">Callback routine called when a property list
        /// is being created and the property value will be initialized</param>
        /// <param name="set">Callback routine called before a new value is
        /// copied into the property's value</param>
        /// <param name="get">Callback routine called when a property value is
        /// retrieved from the property</param>
        /// <param name="delete">Callback routine called when a property is
        /// deleted from a property list</param>
        /// <param name="copy">Callback routine called when a property is
        /// copied from a property list</param>
        /// <param name="compare">Callback routine called when a property is
        /// compared with another property list</param>
        /// <param name="close">Callback routine called when a property list is
        /// being closed and the property value will be disposed of</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t register(hid_t cls, string name, size_t size, IntPtr default_value, prp_create_func_t? create, prp_set_func_t? set, prp_get_func_t? get, prp_delete_func_t? delete, prp_copy_func_t? copy, prp_compare_func_t? compare, prp_close_func_t? close)
        {
            CallbackRoots.ValidateLifetime(create);
            CallbackRoots.ValidateLifetime(set);
            CallbackRoots.ValidateLifetime(get);
            CallbackRoots.ValidateLifetime(delete);
            CallbackRoots.ValidateLifetime(copy);
            CallbackRoots.ValidateLifetime(compare);
            CallbackRoots.ValidateLifetime(close);
            var result = register_native(cls, name, size, default_value, create, set, get, delete, copy, compare, close);
            if (result >= 0)
            {
                CallbackRoots.Retain(create);
                CallbackRoots.Retain(set);
                CallbackRoots.Retain(get);
                CallbackRoots.Retain(delete);
                CallbackRoots.Retain(copy);
                CallbackRoots.Retain(compare);
                CallbackRoots.Retain(close);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pregister2", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t register_native(hid_t cls, string name, size_t size, IntPtr default_value, prp_create_func_t? create, prp_set_func_t? set, prp_get_func_t? get, prp_delete_func_t? delete, prp_copy_func_t? copy, prp_compare_func_t? compare, prp_close_func_t? close);

        /// <summary>
        /// Removes a property from a property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plid">Identifier of the property list to modify</param>
        /// <param name="name">Name of property to remove</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Premove", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t remove(hid_t plid, string name);

        /// <summary>
        /// Delete one or more filters in the filter pipeline.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <param name="filter">Filter to be deleted.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Premove_filter"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t remove_filter
            (hid_t plist_id, H5Z.filter_t filter);

        /// <summary>
        /// Sets a property list value.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plid">Property list identifier to modify</param>
        /// <param name="name">Name of property to modify</param>
        /// <param name="value">Pointer to value to set the property to</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set
            (hid_t plid, string name, IntPtr value);

        /// <summary>
        /// Sets alignment properties of a file access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier for a file access property list.</param>
        /// <param name="threshold">Threshold value.</param>
        /// <param name="alignment">Alignment value.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_alignment"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_alignment
            (hid_t plist, hsize_t threshold, hsize_t alignment);

        /// <summary>
        /// Sets the timing for storage space allocation.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="alloc_time">When to allocate dataset storage space.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_alloc_time"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_alloc_time
            (hid_t plist_id, H5D.alloc_time_t alloc_time);

        /// <summary>
        /// Sets two actions to perform when the size of a dataset’s dimension
        /// being appended reaches a specified boundary.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl_id">Dataset access property list identifier.</param>
        /// <param name="ndims">The number of elements for boundary.</param>
        /// <param name="boundary">The dimension sizes used to determine the
        /// boundary.</param>
        /// <param name="func">The user-defined callback function.</param>
        /// <param name="udata">The user-defined input data.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains the callback until library shutdown. Its state remains caller-owned.</remarks>
        public static herr_t set_append_flush(hid_t dapl_id, uint ndims, hsize_t[] boundary, H5D.append_cb_t? func, IntPtr udata)
        {
            if (boundary == null) throw new ArgumentNullException(nameof(boundary));
            if (ndims > boundary.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(ndims));
            }

            CallbackRoots.ValidateLifetime(func);
            var result = set_append_flush_array_native(dapl_id, ndims, boundary, func, udata);
            if (result >= 0) CallbackRoots.Retain(func);

            return result;
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_append_flush"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_append_flush_array_native(hid_t dapl_id, uint ndims, hsize_t[] boundary, H5D.append_cb_t? func, IntPtr udata);

        /// <summary>
        /// Sets tracking and indexing of attribute creation order.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpl_id">Object creation property list identifier</param>
        /// <param name="crt_order_flags">Flags specifying whether to track and
        /// index attribute creation order</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_attr_creation_order"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_attr_creation_order
            (hid_t ocpl_id, uint crt_order_flags);

        /// <summary>
        /// Sets attribute storage phase change thresholds.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpl_id">Object creation property list identifier</param>
        /// <param name="max_compact">Maximum number of attributes to be stored
        /// in compact storage</param>
        /// <param name="min_dense">Minimum number of attributes to be stored
        /// in dense storage </param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_attr_phase_change"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_attr_phase_change
            (hid_t ocpl_id, uint max_compact = 8, uint min_dense = 6);

        /// <summary>
        /// Sets B-tree split ratios for a dataset transfer property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">The dataset transfer property list identifier.</param>
        /// <param name="left">The B-tree split ratio for left-most nodes.</param>
        /// <param name="middle">The B-tree split ratio for right-most nodes
        /// and lone nodes.</param>
        /// <param name="right">The B-tree split ratio for all other nodes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_btree_ratios"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_btree_ratios
            (hid_t plist, double left, double middle, double right);

        /// <summary>
        /// Sets type conversion and background buffers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier for the dataset transfer property
        /// list.</param>
        /// <param name="size">Size, in bytes, of the type conversion and
        /// background buffers.</param>
        /// <param name="tconv">Pointer to application-allocated type
        /// conversion buffer.</param>
        /// <param name="bkg">Pointer to application-allocated background
        /// buffer.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Keep both supplied buffers valid while this property list or a copy can use them.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_buffer"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_buffer
            (hid_t plist, hsize_t size, IntPtr tconv, IntPtr bkg);

        /// <summary>
        /// Sets the raw data chunk cache parameters.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">File access property list identifier.</param>
        /// <param name="mdc_nelmts">UNSUSED</param>
        /// <param name="rdcc_nslots">The number of chunk slots in the raw
        /// data chunk cache for this dataset.</param>
        /// <param name="rdcc_nbytes">Total size of the raw data chunk cache
        /// in bytes.</param>
        /// <param name="rdcc_w0">The chunk preemption policy for all datasets.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_cache"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_cache
            (hid_t plist_id, int mdc_nelmts, size_t rdcc_nslots, size_t rdcc_nbytes, double rdcc_w0);

        /// <summary>
        /// Sets the character encoding used to encode link and attribute names.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Link creation or attribute creation property
        /// list identifier</param>
        /// <param name="encoding">String encoding character set</param>
        /// <returns>Returns a non-negative valule if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_char_encoding"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_char_encoding
            (hid_t plist_id, H5T.cset_t encoding);

        /// <summary>
        /// Sets the size of the chunks used to store a chunked layout dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="ndims">The number of dimensions of each chunk.</param>
        /// <param name="dims">An array defining the size, in dataset elements,
        /// of each chunk.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_chunk(hid_t plist_id, int ndims, hsize_t[] dims)
        {
            if (dims == null) throw new ArgumentNullException(nameof(dims));
            if (ndims < 0 || ndims > dims.LongLength)
            {
                throw new ArgumentOutOfRangeException(nameof(ndims));
            }

            return set_chunk_array_native(plist_id, ndims, dims);
        }

        /// <summary>Invokes HDF5 after validating the managed array capacity.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_chunk"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_chunk_array_native(hid_t plist_id, int ndims, hsize_t[] dims);

        /// <summary>
        /// Sets the size of the chunks used to store a chunked layout dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="ndims">The number of dimensions of each chunk.</param>
        /// <param name="dims">An array defining the size, in dataset elements,
        /// of each chunk.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_chunk"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_chunk(hid_t plist_id, int ndims, hsize_t* dims);

        /// <summary>
        /// Sets the edge chunk option in a dataset creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">Dataset creation property list identifier.</param>
        /// <param name="opts">Edge chunk option flag.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_chunk_opts"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_chunk_opts
            (hid_t dcpl_id, uint opts);

        /// <summary>
        /// Sets the raw data chunk cache parameters.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl_id">Dataset access property list identifier.</param>
        /// <param name="rdcc_nslots">The number of chunk slots in the raw data
        /// chunk cache for this dataset.</param>
        /// <param name="rdcc_nbytes">The total size of the raw data chunk
        /// cache for this dataset.</param>
        /// <param name="rdcc_w0">The chunk preemption policy for this dataset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_chunk_cache"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_chunk_cache
            (hid_t dapl_id, size_t rdcc_nslots, size_t rdcc_nbytes, double rdcc_w0);

        /// <summary>
        /// Sets properties to be used when an object is copied.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpypl_id">Object copy property list identifier</param>
        /// <param name="copy_options">Copy option(s) to be set</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_copy_object"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_copy_object
            (hid_t ocpypl_id, uint copy_options);

        /// <summary>
        /// Sets write tracking information for core driver, <code>H5FD_CORE</code>.
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="is_enabled">Boolean value specifying whether feature
        /// is enabled.</param>
        /// <param name="page_size">Positive integer specifying size, in bytes,
        /// of write aggregation pages.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        public static herr_t set_core_write_tracking(hid_t fapl_id, hbool_t is_enabled, size_t page_size)
        {
            return set_core_write_tracking_native(fapl_id, is_enabled == 0 ? (byte)0 : (byte)1, page_size);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_core_write_tracking"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_core_write_tracking_native(hid_t fapl_id, hbool_t is_enabled, size_t page_size);

        /// <summary>
        /// Specifies in property list whether to create missing intermediate
        /// groups.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lcpl_id">Link creation property list identifier</param>
        /// <param name="crt_intermed_group">Flag specifying whether to create
        /// intermediate groups upon the creation of an object</param>
        /// <returns>Returns a non-negative valule if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_create_intermediate_group"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_create_intermediate_group
            (hid_t lcpl_id, uint crt_intermed_group);

        /// <summary>
        /// Sets a data transform expression.
        /// </summary>
        /// <param name="plist_id">Identifier of the property list or class</param>
        /// <param name="expression">Pointer to the null-terminated data
        /// transform expression</param>
        /// <returns>Returns a non-negative valule if successful;
        /// otherwise returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_data_transform", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_data_transform
            (hid_t plist_id, string expression);

        /// <summary>
        /// Sets deflate (GNU gzip) compression method and compression level.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <param name="level">Compression level.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_deflate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_deflate(hid_t plist_id, uint level);

        /// <summary>
        /// Sets a file driver.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">File access or data transfer property list
        /// identifier.</param>
        /// <param name="new_driver_id">Driver identifier.</param>
        /// <param name="new_driver_info">Optional struct containing driver
        /// properties.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_driver"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_driver
            (hid_t plist_id, hid_t new_driver_id, IntPtr new_driver_info);

        /// <summary>
        /// Sets the flag to create minimized dataset object headers.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier</param>
        /// <param name="minimize">Flag indicating whether the library will or will not
        /// create minimized dataset object headers</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_dset_no_attrs_hint(hid_t plist_id, hbool_t minimize)
        {
            return set_dset_no_attrs_hint_native(plist_id, minimize == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_dset_no_attrs_hint"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_dset_no_attrs_hint_native(hid_t plist_id, hbool_t minimize);

        /// <summary>
        /// Sets whether to enable error-detection when reading a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Dataset transfer property list identifier.</param>
        /// <param name="check">Specifies whether error checking is enabled or
        /// disabled for dataset read operations.</param>
        /// <returns>Returns a non-negative value if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_edc_check"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_edc_check
            (hid_t plist, H5Z.EDC_t check);

        /// <summary>
        /// Sets the external dataset storage file prefix in the dataset access
        /// property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl">Dataset access property list identifier.</param>
        /// <param name="prefix">Dataset external storage prefix.</param>
        /// <returns>Returns a non-negative value if successful;
        /// otherwise returns a negative value.</returns>
        /// /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_efile_prefix", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_efile_prefix
            (hid_t dapl, string? prefix);

        /// <summary>
        /// Sets the external link traversal file access flag in a link access
        /// property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <param name="flags">The access flag for external link traversal.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_elink_acc_flags"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_elink_acc_flags
            (hid_t lapl_id, uint flags);

        /// <summary>
        /// Sets the external link traversal callback function in a link access
        /// property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier.</param>
        /// <param name="func">User-defined external link traversal callback
        /// function.</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t set_elink_cb(hid_t lapl_id, H5L.elink_traverse_t? func, IntPtr op_data)
        {
            CallbackRoots.ValidateLifetime(func);
            var result = set_elink_cb_native(lapl_id, func, op_data);
            if (result >= 0)
            {
                CallbackRoots.Retain(func);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_elink_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_elink_cb_native(hid_t lapl_id, H5L.elink_traverse_t? func, IntPtr op_data);

        /// <summary>
        /// Sets a file access property list for use in accessing a file
        /// pointed to by an external link.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_elink_fapl"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_elink_fapl
            (hid_t lapl_id, hid_t fapl_id);

        /// <summary>
        /// Sets the number of files that can be held open in an external link
        /// open file cache.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="efc_size">External link open file cache size in number
        /// of files.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_elink_file_cache_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_elink_file_cache_size
            (hid_t fapl_id, uint efc_size);

        /// <summary>
        /// Sets prefix to be applied to external link paths.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">Link access property list identifier</param>
        /// <param name="prefix">Prefix to be applied to external link paths</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_elink_prefix", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_elink_prefix
            (hid_t lapl_id, string? prefix);

        /// <summary>
        /// Sets estimated number of links and length of link names in a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="est_num_entries">Estimated number of links to be
        /// inserted into group</param>
        /// <param name="est_name_len">Estimated average length of link names</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_est_link_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_est_link_info
            (hid_t gcpl_id, uint est_num_entries, uint est_name_len);

        /// <summary>
        /// Controls the library's behavior of evicting metadata associated with a closed object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of a file access property list.</param>
        /// <param name="evict_on_close">Boolean flag, whether the HDF5 object
        /// should be evicted on close.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_evict_on_close(hid_t plist, hbool_t evict_on_close)
        {
            return set_evict_on_close_native(plist, evict_on_close == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_evict_on_close"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_evict_on_close_native(hid_t plist, hbool_t evict_on_close);

        /// <summary>
        /// Adds an external file to the list of external files.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of a dataset creation property list.</param>
        /// <param name="name">Name of an external file.</param>
        /// <param name="offset">Offset, in bytes, from the beginning of the
        /// file to the location in the file where the data starts.</param>
        /// <param name="size">Number of bytes reserved in the file for the
        /// data.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_external", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_external
            (hid_t plist, string name, off_t offset, hsize_t size);

        /// <summary>
        /// Sets offset property for low-level access to a file in a family of files.
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="offset">Offset in bytes within the HDF5 file.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_family_offset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_family_offset
            (hid_t fapl_id, hsize_t offset);

        /// <summary>
        /// Modifies the file access property list to use the
        /// <code>H5FD_CORE</code> driver.
        /// </summary>
        /// <param name="fapl">File access property list identifier.</param>
        /// <param name="increment">Size, in bytes, of memory increments.</param>
        /// <param name="backing_store">Boolean flag indicating whether to
        /// write the file contents to disk when the file is closed.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        public static herr_t set_fapl_core(hid_t fapl, IntPtr increment, hbool_t backing_store)
        {
            return set_fapl_core_native(fapl, increment, backing_store == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fapl_core"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_fapl_core_native(hid_t fapl, IntPtr increment, hbool_t backing_store);

        /// <summary>
        /// Sets the file access property list to use the family driver.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="memb_size">Size in bytes of each file member.</param>
        /// <param name="memb_fapl_id">Identifier of file access property list
        /// for each family member.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fapl_family"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fapl_family
            (hid_t fapl_id, hsize_t memb_size, hid_t memb_fapl_id);

#if NETSTANDARD2_0
        /// <summary>
        /// Invokes the optional direct-I/O property setter when legacy delegate marshalling is active.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate herr_t set_fapl_direct_delegate(hid_t fapl_id, size_t alignment, size_t block_size, size_t cbuf_size);
#endif

        /// <summary>
        /// Configures a file-access property list to use the optional direct-I/O driver.
        /// </summary>
        /// <param name="fapl_id">The file-access property-list identifier.</param>
        /// <param name="alignment">The required memory alignment in bytes.</param>
        /// <param name="block_size">The filesystem block size in bytes.</param>
        /// <param name="cbuf_size">The conversion buffer size in bytes.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The loaded native library does not provide this driver.</exception>
        public static herr_t set_fapl_direct(hid_t fapl_id, size_t alignment, size_t block_size, size_t cbuf_size)
        {
#if NETSTANDARD2_0
            return NativeDependencies.GetOptionalFunction<set_fapl_direct_delegate>("H5Pset_fapl_direct", ref H5Pset_fapl_directCache)(fapl_id, alignment, block_size, cbuf_size);
#else
            var function = (delegate* unmanaged[Cdecl]<hid_t, size_t, size_t, size_t, herr_t>)NativeDependencies.GetOptionalExport("H5Pset_fapl_direct", ref H5Pset_fapl_directCache);

            return function(fapl_id, alignment, block_size, cbuf_size);
#endif
        }

        /// <summary>
        /// Sets up the logging virtual file driver (<code>H5FD_LOG</code>) for
        /// use.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="logfile">Name of the log file.</param>
        /// <param name="flags">Flags specifying the types of logging activity.</param>
        /// <param name="buf_size">The size of the logging buffers, in bytes.</param>
        /// <returns>Returns non-negative if successful. Otherwise returns
        /// negative.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fapl_log", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fapl_log
            (hid_t fapl_id, string? logfile, UInt64 flags, size_t buf_size);

        /// <summary>
        /// Modifies the file access property list to use the
        /// <code>H5FD_SEC2</code> driver.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fapl_sec2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fapl_sec2(hid_t fapl_id);

        /// <summary>
        /// Emulates the old split file driver.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="meta_ext">Metadata filename extension.</param>
        /// <param name="meta_plist_id">File access property list identifier
        /// for the metadata file.</param>
        /// <param name="raw_ext">Raw data filename extension.</param>
        /// <param name="raw_plist_id">File access property list identifier for
        /// the raw data file.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fapl_split", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fapl_split
            (hid_t fapl_id, string? meta_ext, hid_t meta_plist_id, string? raw_ext, hid_t raw_plist_id);

        /// <summary>
        /// Sets the standard I/O driver.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fapl_stdio"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fapl_stdio(hid_t fapl_id);

#if NETSTANDARD2_0
        /// <summary>
        /// Invokes the optional Windows file-driver setter when legacy delegate marshalling is active.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate herr_t set_fapl_windows_delegate(hid_t fapl_id);
#endif

        /// <summary>
        /// Configures a file-access property list to use the optional Windows file driver.
        /// </summary>
        /// <param name="fapl_id">The file-access property-list identifier.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The loaded native library does not provide this driver.</exception>
        public static herr_t set_fapl_windows(hid_t fapl_id)
        {
#if NETSTANDARD2_0
            return NativeDependencies.GetOptionalFunction<set_fapl_windows_delegate>("H5Pset_fapl_windows", ref H5Pset_fapl_windowsCache)(fapl_id);
#else
            var function = (delegate* unmanaged[Cdecl]<hid_t, herr_t>)NativeDependencies.GetOptionalExport("H5Pset_fapl_windows", ref H5Pset_fapl_windowsCache);

            return function(fapl_id);
#endif
        }

        /// <summary>
        /// Sets the file close degree.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="fc_degree">The file close degree property.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fclose_degree"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fclose_degree
            (hid_t fapl_id, H5F.close_degree_t fc_degree);

        /// <summary>
        /// Sets an initial file image in a memory buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="buf_ptr">Pointer to the initial file image, or
        /// <code>NULL</code> if no initial file image is desired</param>
        /// <param name="buf_len">Size of the supplied buffer, or 0 (zero) if
        /// no initial image is desired</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_file_image"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_file_image
            (hid_t fapl_id, IntPtr buf_ptr, size_t buf_len);

        /// <summary>
        /// Sets the callbacks for working with file images.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="callbacks_ptr">Pointer to an instance of the
        /// <code>H5FD.file_image_callbacks_t</code> structure.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Registered callbacks remain rooted until library shutdown. Keep user data valid while a copy or open file can use it.</remarks>
        public static herr_t set_file_image_callbacks
            (hid_t fapl_id, ref H5FD.file_image_callbacks_t callbacks_ptr)
        {
            // A synchronous user-data callback may replace the caller-owned table.
            var callbacks = callbacks_ptr;
            CallbackRoots.ValidateLifetime(callbacks.image_malloc);
            CallbackRoots.ValidateLifetime(callbacks.image_memcpy);
            CallbackRoots.ValidateLifetime(callbacks.image_realloc);
            CallbackRoots.ValidateLifetime(callbacks.image_free);
            CallbackRoots.ValidateLifetime(callbacks.udata_copy);
            CallbackRoots.ValidateLifetime(callbacks.udata_free);
            var native = new H5FD.NativeCallbacks
            {
                image_malloc = callbacks.image_malloc == null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate<H5FD.image_malloc_t>(callbacks.image_malloc),
                image_memcpy = callbacks.image_memcpy == null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate<H5FD.image_memcpy_t>(callbacks.image_memcpy),
                image_realloc = callbacks.image_realloc == null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate<H5FD.image_realloc_t>(callbacks.image_realloc),
                image_free = callbacks.image_free == null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate<H5FD.image_free_t>(callbacks.image_free),
                udata_copy = callbacks.udata_copy == null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate<H5FD.udata_copy_t>(callbacks.udata_copy),
                udata_free = callbacks.udata_free == null ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate<H5FD.udata_free_t>(callbacks.udata_free),
                udata = callbacks.udata
            };
            var result = set_file_image_callbacks_native(fapl_id, ref native);

            if (result >= 0)
            {
                CallbackRoots.Retain(callbacks.image_malloc);
                CallbackRoots.Retain(callbacks.image_memcpy);
                CallbackRoots.Retain(callbacks.image_realloc);
                CallbackRoots.Retain(callbacks.image_free);
                CallbackRoots.Retain(callbacks.udata_copy);
                CallbackRoots.Retain(callbacks.udata_free);
            }

            GC.KeepAlive(callbacks.image_malloc);
            GC.KeepAlive(callbacks.image_memcpy);
            GC.KeepAlive(callbacks.image_realloc);
            GC.KeepAlive(callbacks.image_free);
            GC.KeepAlive(callbacks.udata_copy);
            GC.KeepAlive(callbacks.udata_free);

            return result;
        }

        /// <summary>
        /// Invokes the native <c>H5Pset_file_image_callbacks</c> entry point using a blittable callback table.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_file_image_callbacks"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_file_image_callbacks_native
            (hid_t fapl_id, ref H5FD.NativeCallbacks callbacks_ptr);

        /// <summary>
        /// Sets the file space management strategy and/or free-space section
        /// threshold for an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl">The file creation property list identifier.</param>
        /// <param name="strategy">The strategy for file space management.</param>
        /// <param name="threshold">The free-space section threshold. The
        /// library default is 1, which is to track all free-space sections.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_file_space"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_file_space
            (hid_t fcpl, H5F.file_space_type_t strategy, hsize_t threshold = 1);

        /// <summary>
        /// Sets the file space page size for a file creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl">The file creation property list identifier.</param>
        ///
        /// <param name="fsp_size">File space page size</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_file_space_page_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_file_space_page_size
            (hid_t fcpl, hsize_t fsp_size);

        /// <summary>
        /// Sets the file space handling strategy and persisting free-space
        /// values for a file creation property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl">The file creation property list identifier.</param>
        /// <param name="strategy">The file space handling strategy to be used.</param>
        /// <param name="persist">A boolean value to indicate whether free
        /// space should be persistent or not.</param>
        /// <param name="threshold">The smallest free-space section size that
        /// the free space manager will track.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_file_space_strategy(hid_t fcpl, H5F.fspace_strategy_t strategy, hbool_t persist, hsize_t threshold)
        {
            return set_file_space_strategy_native(fcpl, strategy, persist == 0 ? (byte)0 : (byte)1, threshold);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_file_space_strategy"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_file_space_strategy_native(hid_t fcpl, H5F.fspace_strategy_t strategy, hbool_t persist, hsize_t threshold);

        /// <summary>
        /// Sets the time when fill values are written to a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="fill_time">When to write fill values to a dataset.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fill_time"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fill_time
            (hid_t plist_id, H5D.fill_time_t fill_time);

        /// <summary>
        /// Sets the fill value for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="type_id">Datatype of <paramref name="value"/>.</param>
        /// <param name="value">Pointer to buffer containing value to use as
        /// fill value.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fill_value"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fill_value
            (hid_t plist_id, hid_t type_id, IntPtr value);

        /// <summary>
        /// Adds a filter to the filter pipeline.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <param name="filter_id">Filter identifier for the filter to be
        /// added to the pipeline.</param>
        /// <param name="flags">Bit vector specifying certain general
        /// properties of the filter.</param>
        /// <param name="cd_nelmts">Number of elements in
        /// <code>cd_values</code>.</param>
        /// <param name="cd_values">Auxiliary data for the filter.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <exception cref="ArgumentException">A non-null array has fewer than <paramref name="cd_nelmts"/> elements.</exception>
        public static herr_t set_filter
            (hid_t plist_id, H5Z.filter_t filter_id, uint flags, size_t cd_nelmts, uint[]? cd_values)
        {
            if (cd_values != null && (ulong)cd_values.LongLength < (ulong)cd_nelmts.ToInt64())
            {
                throw new ArgumentException("The cd_values array must contain at least cd_nelmts elements.", nameof(cd_values));
            }

            fixed (uint* cdPtr = cd_values)
            {
                return set_filter_native(plist_id, filter_id, flags, cd_nelmts, cdPtr);
            }
        }

        /// <summary>Imports filter registration on a property list using a client-data pointer.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_filter"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t set_filter_native(hid_t plist_id, H5Z.filter_t filter_id, uint flags, size_t cd_nelmts, uint* cd_values);

        /// <summary>
        /// Sets user-defined filter callback function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Dataset transfer property list identifier.</param>
        /// <param name="func">User-defined filter callback function.</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t set_filter_callback(hid_t plist, H5Z.filter_func_t? func, IntPtr op_data)
        {
            CallbackRoots.ValidateLifetime(func);
            var result = set_filter_callback_native(plist, func, op_data);
            if (result >= 0)
            {
                CallbackRoots.Retain(func);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_filter_callback"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_filter_callback_native(hid_t plist, H5Z.filter_func_t? func, IntPtr op_data);

        /// <summary>
        /// Sets up use of the Fletcher32 checksum filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset or group creation property list
        /// identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_fletcher32"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_fletcher32(hid_t plist_id);

        /// <summary>
        /// Sets garbage collecting references flag.
        /// </summary>
        /// <param name="plist">File access property list identifier.</param>
        /// <param name="gc_ref">Flag setting reference garbage collection to
        /// on (1) or off (0).</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_gc_references"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_gc_reference(hid_t plist, uint gc_ref);

        /// <summary>
        /// Sets number of I/O vectors to be read/written in hyperslab I/O.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dxpl_id">Dataset transfer property list identifier.</param>
        /// <param name="vector_size">Number of I/O vectors to accumulate in
        /// memory for I/O operations.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_hyper_vector_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_hyper_vector_size
            (hid_t dxpl_id, size_t vector_size);

        /// <summary>
        /// Sets the size of the parameter used to control the B-trees for
        /// indexing chunked datasets.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier</param>
        /// <param name="ik">1/2 rank of chunked storage B-tree</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_istore_k"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_istore_k(hid_t fcpl_id, uint ik);

        /// <summary>
        /// Sets the type of storage used to store the raw data for a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of property list to query.</param>
        /// <param name="layout">Type of storage layout for raw data.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_layout"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_layout
            (hid_t plist, H5D.layout_t layout);

        /// <summary>
        /// Sets bounds on library versions, and indirectly format versions,
        /// to be used when creating objects.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">File access property list identifier</param>
        /// <param name="low">The earliest version of the library that will be
        /// used for writing objects, indirectly specifying the earliest object
        /// format version that can be used when creating objects in the file.
        /// </param>
        /// <param name="high">The latest version of the library that will be
        /// used for writing objects, indirectly specifying the latest object
        /// format version that can be used when creating objects in the file.
        /// </param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_libver_bounds"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_libver_bounds
            (hid_t plist, H5F.libver_t low = H5F.libver_t.EARLIEST, H5F.libver_t high = H5F.libver_t.LATEST);

        /// <summary>
        /// Sets creation order tracking and indexing for links in a group.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="crt_order_flags">Creation order flag(s)</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_link_creation_order"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_link_creation_order
            (hid_t gcpl_id, uint crt_order_flags);

        /// <summary>
        /// Sets the parameters for conversion between compact and dense groups.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="max_compact">Maximum number of links for compact
        /// storage</param>
        /// <param name="min_dense">Minimum number of links for dense storage</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_link_phase_change"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_link_phase_change
            (hid_t gcpl_id, uint max_compact = 8, uint min_dense = 6);

        /// <summary>
        /// Specifies the anticipated maximum size of a local heap.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="gcpl_id">Group creation property list identifier</param>
        /// <param name="size_hint">Anticipated maximum size in bytes of
        /// local heap</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_local_heap_size_hint"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_local_heap_size_hint
            (hid_t gcpl_id, size_t size_hint);

        /// <summary>
        /// Sets the callback function that <code>H5Ocopy</code> will invoke
        /// before searching the entire destination file for a matching
        /// committed datatype.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpypl_id">Object copy property list identifier</param>
        /// <param name="func">User-defined callback function</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t set_mcdt_search_cb(hid_t ocpypl_id, H5O.mcdt_search_cb_t? func, IntPtr op_data)
        {
            CallbackRoots.ValidateLifetime(func);
            var result = set_mcdt_search_cb_native(ocpypl_id, func, op_data);
            if (result >= 0)
            {
                CallbackRoots.Retain(func);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_mcdt_search_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_mcdt_search_cb_native(hid_t ocpypl_id, H5O.mcdt_search_cb_t? func, IntPtr op_data);

        /// <summary>
        /// Set the initial metadata cache configuration in the indicated File
        /// Access Property List to the supplied value.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier of the file access property list.</param>
        /// <param name="config_ptr">Reference to the instance of
        /// <code>H5AC.cache_config_t</code> containing the desired
        /// configuration.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_mdc_config(hid_t plist_id, ref H5AC.cache_config_t config_ptr)
        {
            var config = config_ptr;
            config.NormalizeBooleans();

            return set_mdc_config_native(plist_id, ref config);
        }

        /// <summary>Passes the normalized configuration to HDF5.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_mdc_config"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_mdc_config_native(hid_t plist_id, ref H5AC.cache_config_t config_ptr);

        /// <summary>
        /// Sets the metadata cache image option for a file access property list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">Identifier of the file access property list.</param>
        /// <param name="config_ptr">Reference to the instance of
        /// <code>H5AC.cache_image_config_t</code> containing the desired
        /// configuration.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_mdc_image_config(hid_t fapl_id, ref H5AC.cache_image_config_t config_ptr)
        {
            var config = config_ptr;
            config.NormalizeBooleans();

            return set_mdc_image_config_native(fapl_id, ref config);
        }

        /// <summary>Passes the normalized configuration to HDF5.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_mdc_image_config"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_mdc_image_config_native(hid_t fapl_id, ref H5AC.cache_image_config_t config_ptr);

        /// <summary>
        /// Sets metadata cache logging options.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="is_enabled">Whether logging is enabled.</param>
        /// <param name="location">Log file name.</param>
        /// <param name="start_on_access">Whether the logging will begin as
        /// soon as the file is opened or created.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static herr_t set_mdc_log_options(hid_t fapl_id, hbool_t is_enabled, string location, hbool_t start_on_access) =>
            set_mdc_log_options_native(fapl_id, is_enabled == 0 ? (byte)0 : (byte)1, location, start_on_access == 0 ? (byte)0 : (byte)1);

        /// <summary>Passes normalized C boolean flags.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_mdc_log_options", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_mdc_log_options_native(hid_t fapl_id, hbool_t is_enabled, string location, hbool_t start_on_access);

        /// <summary>
        /// Sets the minimum metadata block size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="size">Minimum size, in bytes, of metadata block
        /// allocations.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_meta_block_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_meta_block_size
            (hid_t fapl_id, hsize_t size);

        /// <summary>
        /// Retrieves the number of read attempts from a file access property
        /// list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl">Identifier for a file access property list.</param>
        /// <param name="attempts">The number of read attempts.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_metadata_read_attempts"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_metadata_read_attempts
            (hid_t fapl, uint attempts);

        /// <summary>
        /// Sets up the use of the N-Bit filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_nbit"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_nbit(hid_t plist_id);

        /// <summary>
        /// Sets maximum number of soft or user-defined link traversals.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="lapl_id">File access property list identifier</param>
        /// <param name="nlinks">Maximum number of links to traverse</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_nlinks"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_nlinks
            (hid_t lapl_id, size_t nlinks);

        /// <summary>
        /// Sets the recording of times associated with an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="ocpl_id">Object creation property list identifier</param>
        /// <param name="track_times">Boolean value, 1 or 0, specifying whether
        /// object times are to be tracked</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t set_obj_track_times(hid_t ocpl_id, hbool_t track_times)
        {
            return set_obj_track_times_native(ocpl_id, track_times == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_obj_track_times"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_obj_track_times_native(hid_t ocpl_id, hbool_t track_times);

        /// <summary>
        /// Sets a callback function to invoke when an object flush occurs in
        /// the file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier for a file access property list.</param>
        /// <param name="func">The user-defined callback function.</param>
        /// <param name="udata">The user-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t set_object_flush_cb(hid_t plist_id, H5F.flush_cb_t? func, IntPtr udata)
        {
            CallbackRoots.ValidateLifetime(func);
            var result = set_object_flush_cb_native(plist_id, func, udata);
            if (result >= 0)
            {
                CallbackRoots.Retain(func);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_object_flush_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_object_flush_cb_native(hid_t plist_id, H5F.flush_cb_t? func, IntPtr udata);

        /// <summary>
        /// Sets the maximum size for the page buffer and the minimum
        /// percentage for metadata and raw data pages.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier</param>
        /// <param name="buf_size">Maximum size, in bytes, of the page buffer</param>
        /// <param name="min_meta_perc">Minimum metadata percentage to keep in
        /// the page buffer before allowing pages containing metadata to be
        /// evicted</param>
        /// <param name="min_raw_perc">Minimum raw data percentage to keep in
        /// the page buffer before allowing pages containing raw data to be
        /// evicted</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_page_buffer_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_page_buffer_size
            (hid_t fapl_id, IntPtr buf_size, uint min_meta_perc, uint min_raw_perc);

        /// <summary>
        /// Sets up the use of the scale-offset filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <param name="scale_type">Flag indicating compression method.</param>
        /// <param name="scale_factor">Parameter related to scale. Must be
        /// non-negative.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_scaleoffset"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_scaleoffset
            (hid_t plist_id, H5Z.SO_scale_type_t scale_type, int scale_factor);

        /// <summary>
        /// Configures the specified shared object header message index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier.</param>
        /// <param name="index_num">Index being configured</param>
        /// <param name="mesg_type_flags">Types of messages that should be
        /// stored in this index.</param>
        /// <param name="min_mesg_size">Minimum message size.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_shared_mesg_index"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_shared_mesg_index
            (hid_t fcpl_id, uint index_num, uint mesg_type_flags, uint min_mesg_size);

        /// <summary>
        /// Sets number of shared object header message indexes.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">File creation property list</param>
        /// <param name="nindexes">Number of shared object header message
        /// indexes to be available in files created with this property list</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_shared_mesg_nindexes"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_shared_mesg_nindexes
            (hid_t plist_id, uint nindexes);

        /// <summary>
        /// Sets shared object header message storage phase change thresholds.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier</param>
        /// <param name="max_list">Threshold above which storage of a shared
        /// object header message index shifts from list to B-tree</param>
        /// <param name="min_btree">Threshold below which storage of a shared
        /// object header message index reverts to list format</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_shared_mesg_phase_change"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_shared_mesg_phase_change
            (hid_t fcpl_id, uint max_list, uint min_btree);

        /// <summary>
        /// Sets up use of the shuffle filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Dataset creation property list identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_shuffle"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_shuffle(hid_t plist_id);

        /// <summary>
        /// Sets the maximum size of the data sieve buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="size">Maximum size, in bytes, of data sieve buffer.</param>
        /// <returns>Returns a non-negative value if successful. Otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_sieve_buf_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_sieve_buf_size
            (hid_t fapl_id, size_t size);

        /// <summary>
        /// Sets the byte size of the offsets and lengths used to address
        /// objects in an HDF5 file.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of property list to modify.</param>
        /// <param name="sizeof_addr">Size of an object offset in bytes.</param>
        /// <param name="sizeof_size">Size of an object length in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_sizes"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_sizes
            (hid_t plist, size_t sizeof_addr, size_t sizeof_size);

        /// <summary>
        /// Sets the size of a contiguous block reserved for small data.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fapl_id">File access property list identifier.</param>
        /// <param name="size">Maximum size, in bytes, of the small data block.</param>
        /// <returns>Returns a non-negative value if successful; otherwise a
        /// negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_small_data_block_size"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_small_data_block_size
            (hid_t fapl_id, hsize_t size = 2048);

        /// <summary>
        /// Sets the size of parameters used to control the symbol table nodes.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="fcpl_id">File creation property list identifier</param>
        /// <param name="ik">Symbol table tree rank</param>
        /// <param name="lk">Symbol table node size</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_sym_k"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_sym_k
            (hid_t fcpl_id, uint ik, uint lk);

        /// <summary>
        /// Sets up use of the SZIP compression filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Dataset creation property list identifier.</param>
        /// <param name="options_mask">Choose <see cref="H5Z.SZIP_EC_OPTION_MASK"/> or <see cref="H5Z.SZIP_NN_OPTION_MASK"/>.</param>
        /// <param name="pixels_per_block">An even number from 2 through <see cref="H5Z.SZIP_MAX_PIXELS_PER_BLOCK"/>, no larger than the chunk's element count.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_szip"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_szip
            (hid_t plist, uint options_mask, uint pixels_per_block);

        /// <summary>
        /// Sets user-defined datatype conversion callback function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Dataset transfer property list identifier.</param>
        /// <param name="func">User-defined type conversion callback function.</param>
        /// <param name="op_data">User-defined input data for the callback
        /// function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t set_type_conv_cb(hid_t plist, H5T.conv_except_func_t? func, IntPtr op_data)
        {
            CallbackRoots.ValidateLifetime(func);
            var result = set_type_conv_cb_native(plist, func, op_data);
            if (result >= 0)
            {
                CallbackRoots.Retain(func);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_type_conv_cb"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_type_conv_cb_native(hid_t plist, H5T.conv_except_func_t? func, IntPtr op_data);

        /// <summary>
        /// Sets user block size.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier of property list to modify.</param>
        /// <param name="size">Size of the user-block in bytes.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_userblock"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_userblock(hid_t plist, hsize_t size);

        /// <summary>
        /// Sets the mapping between virtual and source datasets.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dcpl_id">The identifier of the dataset creation
        /// property list that will be used when creating the virtual dataset.</param>
        /// <param name="vspace_id">The dataspace identifier with the selection
        /// within the virtual dataset applied, possibly an unlimited
        /// selection.</param>
        /// <param name="src_file_name">The name of the HDF5 file where the
        /// source dataset is or will be located.</param>
        /// <param name="src_dset_name">The path to the HDF5 dataset in the
        /// file specified by <paramref name="src_file_name"/>. </param>
        /// <param name="src_space_id">The source dataset’s dataspace
        /// identifier with a selection applied, possibly an unlimited
        /// selection</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_virtual", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_virtual
            (hid_t dcpl_id, hid_t vspace_id, string src_file_name, string src_dset_name, hid_t src_space_id);

        /// <summary>
        /// Sets prefix to be applied to VDS source file paths.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl">Dataset access property list identifier.</param>
        /// <param name="prefix">Prefix to be applied to VDS source file paths.</param>
        /// <returns>Returns a non-negative value if successful;
        /// otherwise returns a negative value.</returns>
        /// /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_virtual_prefix", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_virtual_prefix
            (hid_t dapl, string? prefix);

        /// <summary>
        /// Sets the maximum number of missing source files and/or datasets
        /// with the printf-style names when getting the extent of an unlimited
        /// virtual dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="dapl_id">Dataset access property list identifier for
        /// the virtual dataset</param>
        /// <param name="gap_size">Maximum number of files and/or datasets
        /// allowed to be missing for determining the extent of an unlimited
        /// virtual dataset with printf-style mappings</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_virtual_printf_gap"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_virtual_printf_gap
            (hid_t dapl_id, hsize_t gap_size);

        /// <summary>
        /// Sets the view of the virtual dataset (VDS) to include or exclude
        /// missing mapped elements.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist_id">Identifier of the virtual dataset access
        /// property list.</param>
        /// <param name="view">Flag specifying the extent of the data to be
        /// included in the view.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_virtual_view"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_virtual_view
            (hid_t plist_id, H5D.vds_view_t view);

        /// <summary>
        /// Sets the memory manager for variable-length datatype allocation in
        /// <code>H5Dread</code> and <code>H5Dvlen_reclaim</code>.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="plist">Identifier for the dataset transfer property list.</param>
        /// <param name="alloc">User's allocate routine, or <code>NULL</code>
        /// for system <code>malloc</code>.</param>
        /// <param name="alloc_info">Extra parameter for user's allocation
        /// routine. Contents are ignored if preceding parameter is <code>NULL</code>.</param>
        /// <param name="free">User's free routine, or <code>NULL</code>
        /// for system <code>free</code>.</param>
        /// <param name="free_info">Extra parameter for user's free
        /// routine. Contents are ignored if preceding parameter is <code>NULL</code>.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>Native HDF5 stores the callback addresses in the property list or class and in every copy of it. Callbacks must not throw through native code.
        /// The wrapper retains registered delegates until library shutdown. Keep caller-owned state valid while HDF5 can invoke them.</remarks>
        public static herr_t set_vlen_mem_manager(hid_t plist, H5MM.allocate_t? alloc, IntPtr alloc_info, H5MM.free_t? free, IntPtr free_info)
        {
            CallbackRoots.ValidateLifetime(alloc);
            CallbackRoots.ValidateLifetime(free);
            var result = set_vlen_mem_manager_native(plist, alloc, alloc_info, free, free_info);
            if (result >= 0)
            {
                CallbackRoots.Retain(alloc);
                CallbackRoots.Retain(free);
            }

            return result;
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Pset_vlen_mem_manager"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial herr_t set_vlen_mem_manager_native(hid_t plist, H5MM.allocate_t? alloc, IntPtr alloc_info, H5MM.free_t? free, IntPtr free_info);

        /// <summary>
        /// Removes a property from a property list class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p.html
        /// </summary>
        /// <param name="cls">Property list class from which to remove
        /// permanent property</param>
        /// <param name="name">Name of property to remove</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Punregister", StringMarshallingCustomType = typeof(StrictUtf8Marshaller)), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t unregister(hid_t cls, string name);
    }
}
