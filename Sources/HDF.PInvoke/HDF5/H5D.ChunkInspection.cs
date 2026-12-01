using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Provides advanced serial H5D operations.</summary>
    public unsafe sealed partial class H5D
    {
        /// <summary>Prints native dataset storage diagnostics; output is controlled by the HDF5 implementation.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Ddebug"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int debug(long dataset);

        /// <summary>Receives a borrowed coordinate array, filter mask, file address and stored byte size; return zero to continue.</summary>
        /// <remarks>The offset pointer contains one unsigned 64-bit coordinate per dataset dimension and is valid only during the callback.</remarks>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int chunk_iter_t(IntPtr offset, uint filters, ulong address, ulong size, IntPtr state);

        /// <summary>Iterates stored chunk metadata synchronously; callback and state are borrowed until the call returns.</summary>
        /// <remarks>An exception thrown by the callback stops the iteration and is rethrown after the native call returns.</remarks>
        public static int chunk_iter(long dataset, long transfer, chunk_iter_t callback, IntPtr state)
        {
            if (callback == null)
            {
                return chunk_iter_native(dataset, transfer, IntPtr.Zero, state);
            }

            return CallbackBridge.Execute(callback, state, (dataset, transfer), CallbackBridge.ChunkAddress,
                static (s, address, context) => chunk_iter_native(s.dataset, s.transfer, address, context));
        }

        /// <summary>Invokes the native <c>H5Dchunk_iter</c> entry point using its explicit ABI declaration.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Dchunk_iter"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int chunk_iter_native(long dataset, long transfer, IntPtr callback, IntPtr state);

    }
}

