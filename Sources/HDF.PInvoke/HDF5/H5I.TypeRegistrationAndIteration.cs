using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Provides advanced serial H5I operations.</summary>
    public unsafe sealed partial class H5I
    {
        /// <summary>Receives an identifier and caller state.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int iterate_t(long identifier, IntPtr state);

        /// <summary>Registers an identifier type without the obsolete hash-size argument.</summary>
        /// <remarks>The release callback stays rooted until the type is destroyed through this class or H5.close succeeds. It must not throw through native code.</remarks>
        public static type_t register_type2(uint reserved, free_t? release)
        {
            CallbackRoots.ValidateLifetime(release);
            var type = register_type2_native(reserved, release);

            if (type >= 0)
            {
                CallbackRoots.SetIdentifierType((long)type, release);
            }

            GC.KeepAlive(release);

            return type;
        }

        /// <summary>Registers the release callback address; the public forwarder owns its managed lifetime.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iregister_type2"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial type_t register_type2_native(uint reserved, free_t? release);

        /// <summary>Synchronously iterates an application-defined identifier type.</summary>
        /// <remarks>Callback and state are borrowed for this call; return zero to continue, positive to stop, or negative on error. An exception thrown by the callback stops the iteration and is rethrown after the native call returns.</remarks>
        /// <exception cref="ArgumentNullException">The callback is null.</exception>
        public static int iterate(type_t type, iterate_t callback, IntPtr state)
        {
            // Native HDF5 invokes the callback without checking it.
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            return CallbackBridge.Execute(callback, state, type, CallbackBridge.IdentifierAddress,
                static (s, address, context) => iterate_native(s, address, context));
        }

        /// <summary>Invokes the native <c>H5Iiterate</c> entry point using its explicit ABI declaration.</summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Iiterate"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        private static partial int iterate_native(type_t type, IntPtr callback, IntPtr state);
    }
}
