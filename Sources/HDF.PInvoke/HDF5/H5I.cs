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
using ssize_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides HDF5 identifier registration, lookup, and reference-count operations.
    /// </summary>
    public unsafe sealed partial class H5I
    {
        /// <summary>Creates a stateless H5I instance for compatibility. Call the API directly through <see cref="H5I"/>.</summary>
        public H5I() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5I()
        {
            H5.open();
        }

        /// <summary>
        /// Identifies the native object category associated with an HDF5 identifier.
        /// </summary>
        public enum type_t : int
        {
            /// <summary>
            /// uninitialized type.
            /// </summary>
            UNINIT = -2,

            /// <summary>
            /// invalid Type.
            /// </summary>
            BADID = -1,

            /// <summary>
            /// type ID for File objects.
            /// </summary>
            FILE = 1,

            /// <summary>
            /// type ID for Group objects.
            /// </summary>
            GROUP = 2,

            /// <summary>
            /// type ID for Datatype objects.
            /// </summary>
            DATATYPE = 3,

            /// <summary>
            /// type ID for Dataspace objects.
            /// </summary>
            DATASPACE = 4,

            /// <summary>
            /// type ID for Dataset objects.
            /// </summary>
            DATASET = 5,

            /// <summary>
            /// type ID for Map objects.
            /// </summary>
            MAP = 6,

            /// <summary>
            /// type ID for Attribute objects.
            /// </summary>
            ATTR = 7,

            /// <summary>
            /// type ID for virtual file layer.
            /// </summary>
            VFL = 8,

            /// <summary>
            /// type ID for virtual object layer.
            /// </summary>
            VOL = 9,

            /// <summary>
            /// type ID for generic property list classes.
            /// </summary>
            GENPROP_CLS = 10,

            /// <summary>
            /// type ID for generic property lists.
            /// </summary>
            GENPROP_LST = 11,

            /// <summary>
            /// type ID for error classes.
            /// </summary>
            ERROR_CLASS = 12,

            /// <summary>
            /// type ID for error messages.
            /// </summary>
            ERROR_MSG = 13,

            /// <summary>
            /// type ID for error stacks.
            /// </summary>
            ERROR_STACK = 14,

            /// <summary>
            /// type ID for dataspace selection iterator.
            /// </summary>
            SPACE_SEL_ITER = 15,

            /// <summary>
            /// type ID for event sets.
            /// </summary>
            EVENTSET = 16,

            /// <summary>
            /// number of library types, MUST BE LAST!.
            /// </summary>
            NTYPES = 17
        }

        /// <summary>
        /// The size of the native HDF5 identifier type in bytes.
        /// </summary>
        public const int H5_SIZEOF_HID_T = sizeof(long);

        /// <summary>
        /// An invalid object ID. This is also negative for error return.
        /// </summary>
        public const hid_t H5I_INVALID_HID = -1;

        /// <summary>
        /// Function for freeing objects. This function will be called with an
        /// object pointer and optional asynchronous-request output storage. The function
        /// should free the object and return non-negative to indicate that
        /// the object can be removed from the ID type. If the function returns
        /// negative (failure) then the object will remain in the ID type.
        /// </summary>
        /// <param name="obj">The address of the registered native object.</param>
        /// <param name="request">Optional address of an asynchronous-request pointer. Zero means synchronous execution with no output storage. Only write through a nonzero address, using Marshal.WriteIntPtr; write a zero pointer for synchronous completion.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t free_t(IntPtr obj, IntPtr request);

        /// <summary>
        /// Type of the function to compare objects and keys
        /// </summary>
        /// <param name="obj">The address of the registered native object.</param>
        /// <param name="id">The identifier associated with the native object.</param>
        /// <param name="key">The caller-provided search key.</param>
        /// <returns>Zero when the object does not match the search criteria, or a nonzero value when it matches.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int search_func_t(IntPtr obj, hid_t id, IntPtr key);

        /// <summary>
        /// Deletes all identifiers of the given type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">Identifier of identifier type which is to be
        /// cleared of identifiers</param>
        /// <param name="force">Whether or not to force deletion of all
        /// identifiers</param>
        /// <returns>Returns non-negative on success, negative on failure.</returns>
        public static herr_t clear_type(type_t type, hbool_t force)
        {
            return clear_type_native(type, force == 0 ? (byte)0 : (byte)1);
        }

        /// <summary>Calls the native entry point after preparing its managed arguments.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iclear_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t clear_type_native(type_t type, hbool_t force);

        /// <summary>
        /// Decrements the reference count for an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html#gaea2aa78caea892edf2a6a6ac70486ed9
        /// </summary>
        /// <param name="obj_id">Object identifier whose reference count will
        /// be modified.</param>
        /// <returns>Returns a non-negative reference count of the object
        /// identifier after decrementing it, if successful; otherwise a
        /// negative value is returned.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Idec_ref"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int dec_ref(hid_t obj_id);

        /// <summary>
        /// Decrements the reference count on an identifier type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">The identifier of the type whose reference count
        /// is to be decremented</param>
        /// <returns>Returns the current reference count on success, negative
        /// on failure.</returns>
        /// <remarks>Releases the managed root of the type's release callback when the count reaches zero.</remarks>
        public static int dec_type_ref(type_t type)
        {
            var registration = CallbackRoots.IdentifierRegistration((long)type);
            var result = dec_type_ref_native(type);
            if (result == 0 && registration != null && type_exists(type) == 0)
            {
                CallbackRoots.ReleaseIdentifierRegistration((long)type, registration);
            }

            return result;
        }

        /// <summary>Invokes the native <c>H5Idec_type_ref</c> entry point using its explicit ABI declaration.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Idec_type_ref"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int dec_type_ref_native(type_t type);

        /// <summary>
        /// Removes the type type and all identifiers within that type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">Identifier of identifier type which is to be
        /// destroyed</param>
        /// <returns>Returns non-negative on success, negative on failure.</returns>
        /// <remarks>Releases the managed root of the type's release callback on success.</remarks>
        public static herr_t destroy_type(type_t type)
        {
            var registration = CallbackRoots.IdentifierRegistration((long)type);
            var result = destroy_type_native(type);
            if (result >= 0)
            {
                CallbackRoots.ReleaseIdentifierRegistration((long)type, registration);
            }

            return result;
        }

        /// <summary>Invokes the native <c>H5Idestroy_type</c> entry point using its explicit ABI declaration.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Idestroy_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t destroy_type_native(type_t type);

        /// <summary>
        /// Retrieves an identifier for the file containing the specified object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html#ga6ce32e88051e4cdf7d02439d86e5e042
        /// </summary>
        /// <param name="obj_id">Identifier of the object whose associated file
        /// identifier will be returned.</param>
        /// <returns>A file identifier to release with <see cref="H5F.close"/> on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iget_file_id"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_file_id(hid_t obj_id);

        /// <summary>
        /// Retrieves a name of an object based on the object identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="obj_id">Identifier of the object. This identifier can
        /// refer to a group, dataset, or named datatype.</param>
        /// <param name="name">A name associated with the identifier.</param>
        /// <param name="size">The size of the name buffer; must be the size of
        /// the name in bytes plus 1 for a <code>NULL</code> terminator.</param>
        /// <returns>Returns the length of the name if successful, returning 0
        /// (zero) if no name is associated with the identifier. Otherwise
        /// returns a negative value.</returns>
        /// <remarks>Managed strings are marshalled as UTF-8.</remarks>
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
        /// Invokes the native <c>H5Iget_name</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iget_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_name_utf8(hid_t obj_id, byte* buffer, size_t size);

        /// <summary>
        /// Retrieves the reference count for an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html#gac9638ade14cc75b7b125b3723f319c81
        /// </summary>
        /// <param name="obj_id">Object identifier whose reference count will
        /// be retrieved.</param>
        /// <returns>Returns a non-negative current reference count of the
        /// object identifier if successful; otherwise a negative value is
        /// returned.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iget_ref"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int get_ref(hid_t obj_id);

        /// <summary>
        /// Retrieves the type of an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html#ga4941435d4d64de3d7095d2316f415f2d
        /// </summary>
        /// <param name="obj_id">Object identifier whose type is to be
        /// determined.</param>
        /// <returns>Returns the object type if successful; otherwise
        /// <code>H5I_BADID</code>.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iget_type"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial type_t get_type(hid_t obj_id);

        /// <summary>
        /// Retrieves the reference count on an ID type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">The identifier of the type whose reference count
        /// is to be retrieved</param>
        /// <returns>Returns the current reference count on success, negative
        /// on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iget_type_ref"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int H5Iget_type_ref(type_t type);

        /// <inheritdoc cref="H5Iget_type_ref"/>
        public static int get_type_ref(type_t type) => H5Iget_type_ref(type);

        /// <summary>
        /// Increments the reference count for an object.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html#ga3fd0c157704573965cafd6e1aa7f368f
        /// </summary>
        /// <param name="obj_id">Object identifier whose reference count will
        /// be modified.</param>
        /// <returns>Returns a non-negative reference count of the object ID
        /// after incrementing it if successful; otherwise a negative value is
        /// returned.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iinc_ref"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int inc_ref(hid_t obj_id);

        /// <summary>
        /// Increments the reference count on an ID type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">The identifier of the type whose reference count
        /// is to be incremented</param>
        /// <returns>Returns the current reference count on success, negative
        /// on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iinc_type_ref"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int inc_type_ref(type_t type);

        /// <summary>
        /// Determines whether an identifier is valid.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html#ga20eb10c559d9ed5ba6f77b31d6a3ba9a
        /// </summary>
        /// <param name="obj_id">Identifier to validate</param>
        /// <returns>Returns <code>TRUE</code> if <paramref name="obj_id"/> is
        /// valid and <code>FALSE</code> if invalid.
        /// Otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iis_valid"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t is_valid(hid_t obj_id);

        /// <summary>
        /// Returns the number of identifiers in a given identifier type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">Identifier for the identifier type whose member
        /// count will be retrieved</param>
        /// <param name="num_members">Number of identifiers of the specified
        /// identifier type.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Inmembers"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t nmembers
            (type_t type, ref hsize_t num_members);

        /// <summary>
        /// Returns the object referenced by id.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="id">ID to be dereferenced</param>
        /// <param name="id_type">ID type to which id should belong</param>
        /// <returns>Pointer to the object referenced by id on success,
        /// <code>NULL</code> on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iobject_verify"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr object_verify
            (hid_t id, type_t id_type);

        /// <summary>
        /// Creates and returns a new ID.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">The identifier of the type to which the new ID
        /// will belong</param>
        /// <param name="obj">Pointer to memory for the library to store</param>
        /// <returns>Returns the new ID on success, negative on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iregister"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t register(type_t type, IntPtr obj);

        /// <summary>
        /// Creates and returns a new ID type.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="hash_size">Size of the hash table (in entries) used to
        /// store IDs for the new type</param>
        /// <param name="reserved">Number of reserved IDs for the new type</param>
        /// <param name="free_func">Function used to deallocate space for a
        /// single ID</param>
        /// <returns>Returns the type identifier on success, negative on
        /// failure.</returns>
        /// <remarks>The release callback stays rooted until the type is destroyed through this class or H5.close succeeds. It must not throw through native code.</remarks>
        public static type_t register_type(size_t hash_size, uint reserved, free_t? free_func)
        {
            CallbackRoots.ValidateLifetime(free_func);
            var type = register_type_native(hash_size, reserved, free_func);

            if (type >= 0)
            {
                CallbackRoots.SetIdentifierType((long)type, free_func);
            }

            GC.KeepAlive(free_func);

            return type;
        }

        /// <summary>Registers the release callback address; the public forwarder owns its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iregister_type1"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial type_t register_type_native
            (size_t hash_size, uint reserved, free_t? free_func);

        /// <summary>
        /// Removes an ID from internal storage.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="id">The ID to be removed from internal storage</param>
        /// <param name="id_type">The identifier of the type whose reference
        /// count is to be retrieved</param>
        /// <returns>Returns a pointer to the memory referred to by id on
        /// success, <code>NULL</code> on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iremove_verify"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial IntPtr remove_verify
            (hid_t id, type_t id_type);

        /// <summary>
        /// Finds the memory referred to by an ID within the given ID type such
        /// that some criterion is satisfied.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">The identifier of the type to be searched</param>
        /// <param name="func">The function defining the search criteria</param>
        /// <param name="key">A key for the search function</param>
        /// <returns>Returns a pointer to the object which satisfies the search
        /// function on success, NULL on failure.</returns>
        /// <remarks>An exception thrown by <paramref name="func"/> stops the search and is rethrown after the native call returns.</remarks>
        /// <exception cref="ArgumentNullException">The search function is null.</exception>
        public static IntPtr search(type_t type, search_func_t func, IntPtr key)
        {
            // Native HDF5 invokes the search function without checking it.
            if (func == null)
            {
                throw new ArgumentNullException(nameof(func));
            }

            return CallbackBridge.Execute(func, key, type, CallbackBridge.SearchAddress,
                static (s, address, context) => search_native(s, address, context));
        }

        /// <summary>Invokes the native <c>H5Isearch</c> entry point using its explicit ABI declaration.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Isearch"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial IntPtr search_native
            (type_t type, IntPtr func, IntPtr key);

        /// <summary>
        /// Determines whether an identifier type is registered.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_i.html
        /// </summary>
        /// <param name="type">Identifier type.</param>
        /// <returns>Returns 1 if the type is registered and 0 if not. Returns
        /// a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Itype_exists"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t type_exists(type_t type);
    }
}
