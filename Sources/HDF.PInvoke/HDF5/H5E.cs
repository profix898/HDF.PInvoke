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
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using size_t = System.IntPtr;
using ssize_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides HDF5 error-stack operations and predefined error identifiers.
    /// </summary>
    public unsafe sealed partial class H5E
    {
        /// <summary>Creates a stateless H5E instance for compatibility. Call the API directly through <see cref="H5E"/>.</summary>
        public H5E() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5E()
        {
            H5.open();
        }

        /// <summary>
        /// Value for the default error stack
        /// </summary>
        public const hid_t DEFAULT = 0;

        /// <summary>
        /// Different kinds of error information
        /// </summary>
        public enum type_t
        {
            /// <summary>
            /// Selects the major error category.
            /// </summary>
            MAJOR,

            /// <summary>
            /// Selects the more specific minor error category.
            /// </summary>
            MINOR
        }

        /// <summary>
        /// Information about an error; element of error stack
        /// </summary>
        public struct error_t
        {
            /// <summary>
            /// class ID
            /// </summary>
            public hid_t cls_id;

            /// <summary>
            /// major error ID
            /// </summary>
            public hid_t maj_num;

            /// <summary>
            /// minor error ID
            /// </summary>
            public hid_t min_num;

            /// <summary>
            /// line in file where error occurs
            /// </summary>
            public uint line;

            /// <summary>
            /// function in which error occurred
            /// </summary>
            public string? func_name;

            /// <summary>
            /// file in which error occurred
            /// </summary>
            public string? file_name;

            /// <summary>
            /// optional supplied description
            /// </summary>
            public string? desc;
        };

        /// <summary>
        /// Callback for error handling.
        /// </summary>
        /// <param name="estack">Error stack identifier</param>
        /// <param name="client_data">Pointer to client data in the format
        /// expected by the user-defined function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t auto_t
        (
        hid_t estack,
        IntPtr client_data
        );

        /// <summary>
        /// Callback for H5E.walk
        /// </summary>
        /// <param name="n">Indexed position of the error in the stack.</param>
        /// <param name="err_desc">Reference to a data structure describing the
        /// error.</param>
        /// <param name="client_data">Pointer to client data in the format
        /// expected by the user-defined function.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public delegate herr_t walk_t
        (
        uint n,
        ref error_t err_desc,
        IntPtr client_data
        );

        /// <summary>
        /// Error stack traversal direction
        /// </summary>
        public enum direction_t
        {
            /// <summary>
            /// begin deep, end at API function [value = 0]
            /// </summary>
            H5E_WALK_UPWARD = 0,

            /// <summary>
            /// begin at API function, end deep [value = 1]
            /// </summary>
            H5E_WALK_DOWNWARD = 1
        }

        /// <summary>
        /// Determines type of error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga031740bbe952c10272f7e43b87565d2f
        /// </summary>
        /// <param name="estack_id">The error stack identifier</param>
        /// <param name="is_stack">A flag indicating which error stack typedef
        /// the specified error stack conforms to.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eauto_is_v2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t auto_is_v2
            (hid_t estack_id, ref uint is_stack);

        /// <summary>
        /// Clears the specified error stack or the error stack for the current
        /// thread.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#gac9d90679c7879f3c4ebce858aaa9dfb2
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eclear2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t clear(hid_t estack_id);

        /// <summary>
        /// Closes an error message identifier.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga65b660eb16b25cc008585ba8990e8b15
        /// </summary>
        /// <param name="msg_id">Error message identifier.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eclose_msg"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close_msg(hid_t msg_id);

        /// <summary>
        /// Closes object handle for error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga41c2ed13fd6aac6e413fe7383b9090fa
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eclose_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t close_stack(hid_t estack_id);

        /// <summary>
        /// Add major error message to an error class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga99a705d98873dcdd1bb6f9d5eebc5afd
        /// </summary>
        /// <param name="cls">Error class identifier.</param>
        /// <param name="msg_type">The type of the error message.</param>
        /// <param name="msg">Major error message.</param>
        /// <returns>Returns a message identifier on success; otherwise returns
        /// a negative value.</returns>
        /// <remarks>Managed strings are marshalled as UTF-8.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ecreate_msg", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_msg
            (hid_t cls, type_t msg_type, string msg);

        /// <summary>
        /// Creates a new empty error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga8bfca811dc01e97b4ab0736dd8775b39
        /// </summary>
        /// <returns>Returns an error stack identifier on success; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ecreate_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t create_stack();

        /// <summary>
        /// Returns the settings for the automatic error stack traversal
        /// function and its data.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html
        /// </summary>
        /// <param name="estack_id">Error stack identifier.
        /// <code>H5E_DEFAULT</code> indicates the current stack.</param>
        /// <param name="func">The function currently set to be called upon an
        /// error condition.</param>
        /// <param name="client_data">Data currently set to be passed to the
        /// error function.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        public static herr_t get_auto(hid_t estack_id, ref auto_t? func, ref IntPtr client_data)
        {
            // Callback outputs are borrowed; convert them only after native success.
            var result = get_auto_native(estack_id, out var funcPointer, ref client_data);

            if (result >= 0)
            {
                func = funcPointer == IntPtr.Zero ? null : CallbackRoots.GetErrorHandler(funcPointer);
            }

            return result;
        }

        /// <summary>Reads native callback addresses without by-reference delegate marshalling.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eget_auto2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t get_auto_native(hid_t estack_id, out IntPtr func, ref IntPtr client_data);

        /// <summary>
        /// Retrieves error class name.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html
        /// </summary>
        /// <param name="class_id">Error class identifier.</param>
        /// <param name="name">The name of the class to be queried.</param>
        /// <param name="size">The length of class name to be returned by
        /// this function.</param>
        /// <returns>Returns non-negative value as on success; otherwise
        /// returns negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        public static ssize_t get_class_name(
            hid_t class_id, StringBuilder? name, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(name, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_class_name_utf8(class_id, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, name);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Eget_class_name</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eget_class_name"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_class_name_utf8(
            hid_t class_id, byte* buffer, size_t size);

        /// <summary>
        /// Returns copy of current error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#gac66c0955a6d821a472a3a408cdc95ae6
        /// </summary>
        /// <returns>Returns an error stack identifier on success; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eget_current_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t get_current_stack();

        /// <summary>
        /// Retrieves an error message.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html
        /// </summary>
        /// <param name="msg_id">Idenfier for error message to be queried.</param>
        /// <param name="msg_type">The type of the error message.</param>
        /// <param name="msg">Error message buffer.</param>
        /// <param name="size">The length of error message to be returned by
        /// this function.</param>
        /// <returns>Returns the size of the error message in bytes on success;
        /// otherwise returns a negative value.</returns>
        public static ssize_t get_msg(
            hid_t msg_id, ref type_t msg_type, StringBuilder? msg, size_t size)
        {
            using (var scratch = Utf8Buffer.Rent(msg, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_msg_utf8(msg_id, ref msg_type, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, msg);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5Eget_msg</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eget_msg"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_msg_utf8(
            hid_t msg_id, ref type_t msg_type, byte* buffer, size_t size);

        /// <summary>
        /// Retrieves the number of error messages in an error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga5c42673e2059c385a95ce3c597e0756d
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eget_num"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial ssize_t get_num(hid_t estack_id);

        /// <summary>
        /// Deletes specified number of error messages from the error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga818569ac92695fb1a7836c2389faa2ba
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <param name="count">The number of error messages to be deleted from
        /// the top of error stack.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Epop"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t pop(hid_t estack_id, size_t count);

        /// <summary>
        /// Prints the specified error stack in a default manner.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#gae86ab32e85028412c731cf0f2b8d1f56
        /// </summary>
        /// <param name="estack_id">Identifier of the error stack to be printed.</param>
        /// <param name="stream">File pointer, or stderr if NULL.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eprint2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t print
            (hid_t estack_id, IntPtr stream);

        /// <summary>
        /// Pushes new error record onto error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html
        /// </summary>
        /// <param name="estack_id">Identifier of the error stack to which the
        /// error record is to be pushed. If the identifier is
        /// <code>H5E.DEFAULT</code> , the error record will be pushed to the
        /// current stack.</param>
        /// <param name="file">Name of the file in which the error was
        /// detected.</param>
        /// <param name="func">Name of the function in which the error was
        /// detected.</param>
        /// <param name="line">Line number within the file at which the error
        /// was detected.</param>
        /// <param name="class_id">Error class identifier.</param>
        /// <param name="major_id">Major error identifier.</param>
        /// <param name="minor_id">Minor error identifier.</param>
        /// <param name="msg">Error description string.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        /// <remarks>String inputs use UTF-8. For encoded output, prefer the byte-buffer overload.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "HDFPinvoke_push_message", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t push_native
            (hid_t estack_id, string file, string func, uint line, hid_t class_id, hid_t major_id, hid_t minor_id, string msg);

        /// <summary>
        /// Pushes a literal UTF-8 message; percent signs are not treated as native varargs.
        /// </summary>
        /// <param name="estack_id">The error-stack identifier, or H5E.DEFAULT for the current stack.</param>
        /// <param name="file">The source filename associated with the error, marshalled as UTF-8.</param>
        /// <param name="func">The function name associated with the error, marshalled as UTF-8.</param>
        /// <param name="line">The source line number associated with the error.</param>
        /// <param name="class_id">The error-class identifier.</param>
        /// <param name="major_id">The major error-message identifier.</param>
        /// <param name="minor_id">The minor error-message identifier.</param>
        /// <param name="msg">The literal error message, marshalled as UTF-8; percent signs are not format placeholders.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        /// <remarks>Native HDF5 copies the strings without checking for null, so null arguments are passed as empty strings.</remarks>
        public static herr_t push(hid_t estack_id, string? file, string? func, uint line,
            hid_t class_id, hid_t major_id, hid_t minor_id, string? msg) =>
            push_native(estack_id, file ?? string.Empty, func ?? string.Empty, line, class_id, major_id, minor_id,
                msg ?? string.Empty);

        /// <summary>
        /// Registers a client library or application program to the HDF5 error
        /// API.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga70ecfb35ab871ddb1cd2dfa0ac5f740c
        /// </summary>
        /// <param name="cls_name">Name of the error class.</param>
        /// <param name="lib_name">Name of the client library or application to
        /// which the error class belongs.</param>
        /// <param name="version">Version of the client library or application
        /// to which the error class belongs. Must not be null.</param>
        /// <returns>Returns a class identifier on success; otherwise returns a
        /// negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eregister_class", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial hid_t register_class
            (string cls_name, string lib_name, string version);

        /// <summary>
        /// Turns automatic error printing on or off.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <param name="func">Function to be called upon an error condition.</param>
        /// <param name="client_data">Data passed to the error function.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// a negative value.</returns>
        /// <remarks>The handler stays rooted until successful H5.close because stacks can copy the handler. It must not throw through native code.</remarks>
        public static herr_t set_auto(hid_t estack_id, auto_t? func, IntPtr client_data)
        {
            CallbackRoots.ValidateLifetime(func);
            var result = set_auto_native(estack_id, func, client_data);

            if (result >= 0)
            {
                CallbackRoots.Retain(func);
            }

            GC.KeepAlive(func);

            return result;
        }

        /// <summary>Registers the handler address; the public forwarder owns its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eset_auto2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial herr_t set_auto_native
            (hid_t estack_id, auto_t? func, IntPtr client_data);

        /// <summary>
        /// Replaces the current error stack.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga155715dd456c2b62a0b567e970af3473
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eset_current_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_current_stack(hid_t estack_id);

        /// <summary>
        /// Removes an error class.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html#ga0383710d3984d19d3d2006d1151b88a2
        /// </summary>
        /// <param name="class_id">Error class identifier.</param>
        /// <returns>Returns a non-negative value on success; otherwise returns
        /// a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eunregister_class"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t unregister_class(hid_t class_id);

        /// <summary>
        /// Walks the specified error stack, calling the specified function.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_e.html
        /// </summary>
        /// <param name="estack_id">Error stack identifier.</param>
        /// <param name="direction">Direction in which the error stack is to be
        /// walked.</param>
        /// <param name="func">Function to be called for each error encountered.</param>
        /// <param name="client_data">Data to be passed with
        /// <paramref name="func"/>.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        public static herr_t walk
            (hid_t estack_id, direction_t direction, walk_t? func,
            IntPtr client_data) => ErrorWalk.Invoke(estack_id, direction, func, client_data);
    }
}
