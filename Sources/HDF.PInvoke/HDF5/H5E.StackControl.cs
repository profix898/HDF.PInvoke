using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Provides advanced serial H5E operations.</summary>
    public unsafe sealed partial class H5E
    {
        /// <summary>Appends an error stack; a nonzero closeSource transfers ownership and closes the source stack.</summary>
        public static int append_stack(long destination, long source, byte closeSource) =>
            append_stack_native(destination, source, closeSource == 0 ? (byte)0 : (byte)1);

        /// <summary>Passes a canonical C boolean to HDF5.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eappend_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int append_stack_native(long destination, long source, byte closeSource);

        /// <summary>Gets whether recording errors on the stack is paused.</summary>
        public static int is_paused(long stack, out byte paused)
        {
            paused = default;

            return is_paused_native(stack, ref paused);
        }

        /// <summary>Passes initialized output storage to the native operation.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eis_paused"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int is_paused_native(long stack, ref byte paused);

        /// <summary>Pauses recording errors on the specified stack.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Epause_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int pause_stack(long stack);

        /// <summary>Resumes recording errors on the specified stack.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Eresume_stack"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial int resume_stack(long stack);

    }
}

