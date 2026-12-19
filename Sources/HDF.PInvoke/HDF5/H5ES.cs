using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Provides native event-set lifecycle, completion and error inspection.</summary>
    /// <remarks>Event sets do not own application buffers. Keep all operation buffers and callbacks alive until completion; the packaged native connector executes synchronously.</remarks>
    public unsafe sealed partial class H5ES
    {
        /// <summary>Creates a stateless H5ES instance for compatibility. Call the API directly through <see cref="H5ES"/>.</summary>
        public H5ES() { }

        /// <summary>Initializes native HDF5 before using event sets.</summary>
        static H5ES()
        {
            H5.open();
        }

        /// <summary>Requests synchronous execution without tracking an event.</summary>
        public const long NONE = 0;

        /// <summary>Waits until all queued operations complete.</summary>
        public const ulong WAIT_FOREVER = ulong.MaxValue;

        /// <summary>Polls completion without waiting.</summary>
        public const ulong WAIT_NONE = 0;

        /// <summary>Reports the completion state of an operation.</summary>
        public enum status_t
        {
            /// <summary>The operation has not completed.</summary>
            IN_PROGRESS = 0,

            /// <summary>The operation completed successfully.</summary>
            SUCCEED = 1,

            /// <summary>The operation was canceled.</summary>
            CANCELED = 2,

            /// <summary>The operation failed.</summary>
            FAIL = 3
        }

        /// <summary>Contains borrowed operation metadata valid during an event callback.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct op_info_t
        {
            /// <summary>Borrowed UTF-8 API name.</summary>
            public IntPtr api_name;

            /// <summary>Borrowed UTF-8 argument description.</summary>
            public IntPtr api_args;

            /// <summary>Borrowed UTF-8 source filename.</summary>
            public IntPtr app_file_name;

            /// <summary>Borrowed UTF-8 source function name.</summary>
            public IntPtr app_func_name;

            /// <summary>Source line number.</summary>
            public uint app_line_num;

            /// <summary>Operation insertion counter.</summary>
            public ulong op_ins_count;

            /// <summary>Insertion timestamp.</summary>
            public ulong op_ins_ts;

            /// <summary>Execution start timestamp.</summary>
            public ulong op_exec_ts;

            /// <summary>Execution duration in nanoseconds.</summary>
            public ulong op_exec_time;
        }

        /// <summary>Owns error information returned by get_err_info; release its strings and error stack through free_err_info.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct err_info_t
        {
            /// <summary>Record-owned UTF-8 API name.</summary>
            public IntPtr api_name;

            /// <summary>Record-owned UTF-8 argument description.</summary>
            public IntPtr api_args;

            /// <summary>Record-owned UTF-8 source filename.</summary>
            public IntPtr app_file_name;

            /// <summary>Record-owned UTF-8 source function name.</summary>
            public IntPtr app_func_name;

            /// <summary>Source line number.</summary>
            public uint app_line_num;

            /// <summary>Operation insertion counter.</summary>
            public ulong op_ins_count;

            /// <summary>Insertion timestamp.</summary>
            public ulong op_ins_ts;

            /// <summary>Execution start timestamp.</summary>
            public ulong op_exec_ts;

            /// <summary>Execution duration in nanoseconds.</summary>
            public ulong op_exec_time;

            /// <summary>Identifies the error stack owned by this error record.</summary>
            public long err_stack_id;
        }

        /// <summary>Receives a borrowed <see cref="op_info_t"/> pointer for a newly inserted operation; do not throw through native code.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int event_insert_t(IntPtr information, IntPtr state);

        /// <summary>Receives a borrowed <see cref="op_info_t"/> pointer, completion status and error stack; do not throw through native code.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int event_complete_t(IntPtr information, status_t status, long errorStack, IntPtr state);

        /// <summary>Creates an event set; wait for operations and then release it with close.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5EScreate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial long create();

        /// <summary>Waits up to timeout nanoseconds and reports remaining operations and error status.</summary>
        public static int wait(long events, ulong timeout, out UIntPtr inProgress, out byte errorOccurred)
        {
            inProgress = default;
            errorOccurred = default;

            return wait_native(events, timeout, ref inProgress, ref errorOccurred);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESwait"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int wait_native(long events, ulong timeout, ref UIntPtr inProgress, ref byte errorOccurred);

        /// <summary>Requests cancellation; operations reported as not canceled still require completion before buffers are released.</summary>
        public static int cancel(long events, out UIntPtr notCanceled, out byte errorOccurred)
        {
            notCanceled = default;
            errorOccurred = default;

            return cancel_native(events, ref notCanceled, ref errorOccurred);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5EScancel"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int cancel_native(long events, ref UIntPtr notCanceled, ref byte errorOccurred);

        /// <summary>Gets the number of active events.</summary>
        public static int get_count(long events, out UIntPtr count)
        {
            count = default;

            return get_count_native(events, ref count);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESget_count"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_count_native(long events, ref UIntPtr count);

        /// <summary>Gets the operation insertion counter.</summary>
        public static int get_op_counter(long events, out ulong counter)
        {
            counter = default;

            return get_op_counter_native(events, ref counter);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESget_op_counter"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_op_counter_native(long events, ref ulong counter);

        /// <summary>Gets whether an event failed.</summary>
        public static int get_err_status(long events, out byte errorOccurred)
        {
            errorOccurred = default;

            return get_err_status_native(events, ref errorOccurred);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESget_err_status"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_err_status_native(long events, ref byte errorOccurred);

        /// <summary>Gets the number of stored errors.</summary>
        public static int get_err_count(long events, out UIntPtr count)
        {
            count = default;

            return get_err_count_native(events, ref count);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESget_err_count"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_err_count_native(long events, ref UIntPtr count);

        /// <summary>Transfers error records into caller-owned storage sized for capacity err_info_t elements.</summary>
        /// <remarks>Release the cleared records with free_err_info, then free the storage itself. The returned strings and stack identifiers belong to the records.</remarks>
        public static int get_err_info(long events, UIntPtr capacity, IntPtr information, out UIntPtr cleared)
        {
            cleared = default;

            return get_err_info_native(events, capacity, information, ref cleared);
        }

        /// <summary>Passes initialized output storage to HDF5, including for the empty event set.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESget_err_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int get_err_info_native(long events, UIntPtr capacity, IntPtr information, ref UIntPtr cleared);

        /// <summary>Releases strings and stack identifiers in count error records, leaving the array storage caller-owned.</summary>
        /// <remarks>Call only when get_err_info returned a positive record count; HDF5 rejects zero.</remarks>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESfree_err_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int free_err_info(UIntPtr count, IntPtr information);

        /// <summary>Registers an insertion callback.</summary>
        /// <remarks>The callback stays rooted until replacement, final event-set closure through this API, or HDF5 shutdown. Keep state alive for the same period; the callback must not throw through native code.</remarks>
        public static int register_insert_func(long events, event_insert_t callback, IntPtr state)
        {
            lock (CallbackRoots.IdentifierLock)
            {
                if (events != NONE) CallbackRoots.ValidateLifetime(callback);
                var result = register_insert_func_native(events, callback, state);

                if (result >= 0 && events != NONE)
                {
                    CallbackRoots.SetEventHandler(events, true, callback);
                }

                GC.KeepAlive(callback);

                return result;
            }
        }

        /// <summary>Registers the insertion callback address; the public forwarder owns its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESregister_insert_func"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int register_insert_func_native(long events, event_insert_t callback, IntPtr state);

        /// <summary>Registers a completion callback.</summary>
        /// <remarks>The callback stays rooted until replacement, final event-set closure through this API, or HDF5 shutdown. Keep state alive for the same period; the callback must not throw through native code.</remarks>
        public static int register_complete_func(long events, event_complete_t callback, IntPtr state)
        {
            lock (CallbackRoots.IdentifierLock)
            {
                if (events != NONE) CallbackRoots.ValidateLifetime(callback);
                var result = register_complete_func_native(events, callback, state);

                if (result >= 0 && events != NONE)
                {
                    CallbackRoots.SetEventHandler(events, false, callback);
                }

                GC.KeepAlive(callback);

                return result;
            }
        }

        /// <summary>Registers the completion callback address; the public forwarder owns its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESregister_complete_func"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int register_complete_func_native(long events, event_complete_t callback, IntPtr state);

        /// <summary>Closes an event set after pending operations have completed.</summary>
        public static int close(long events)
        {
            lock (CallbackRoots.IdentifierLock)
            {
                var status = close_native(events);
                if (status >= 0 && events != NONE && H5I.is_valid(events) == 0)
                {
                    CallbackRoots.SetEventHandler(events, true, null);
                    CallbackRoots.SetEventHandler(events, false, null);
                }

                return status;
            }
        }

        /// <summary>Releases one native event-set reference.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5ESclose"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int close_native(long events);

    }
}

