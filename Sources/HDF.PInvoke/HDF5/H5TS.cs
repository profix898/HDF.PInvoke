using System;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    /// <summary>Configures worker threads used internally by the HDF5 library.</summary>
    public static unsafe class H5TS
    {
        /// <summary>Caches the optional H5TSset_internal_threads export after successful resolution.</summary>
#if NETSTANDARD2_0
        private static set_internal_threads_delegate? H5TSset_internal_threadsCache;
#else
        private static IntPtr H5TSset_internal_threadsCache;
#endif

        /// <summary>Sets the worker count for eligible chunked dataset reads.</summary>
        /// <param name="count">Number of workers. Zero or one shuts down the worker pool.</param>
        /// <returns>A nonnegative status on success.</returns>
        /// <remarks>Applications must continue serializing calls to the packaged HDF5 library.</remarks>
        /// <exception cref="PlatformNotSupportedException">The native HDF5 build omits internal thread support.</exception>
        public static int set_internal_threads(uint count)
        {
#if NETSTANDARD2_0
            return NativeDependencies.GetOptionalFunction<set_internal_threads_delegate>("H5TSset_internal_threads", ref H5TSset_internal_threadsCache)(count);
#else
            var function = (delegate* unmanaged[Cdecl]<uint, int>)NativeDependencies.GetOptionalExport("H5TSset_internal_threads", ref H5TSset_internal_threadsCache);

            return function(count);
#endif
        }

#if NETSTANDARD2_0
        /// <summary>Calls the optional H5TSset_internal_threads export using the native C calling convention.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int set_internal_threads_delegate(uint count);
#endif
    }
}
