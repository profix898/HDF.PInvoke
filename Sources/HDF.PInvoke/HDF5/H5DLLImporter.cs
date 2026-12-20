using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
#if NETSTANDARD2_0
using NativeLibrary = HDF.PInvoke.LegacyNativeLibrary;
#endif

namespace HDF.PInvoke
{
    /// <summary>
    /// Resolves globals from the same handle used by every core P/Invoke.
    /// </summary>
    internal sealed class H5DLLImporter
    {
        /// <summary>Remains null until the core and its initialization flags are resolved.</summary>
        private static H5DLLImporter? instance;

        /// <summary>
        /// Provides the shared accessor for identifiers exported by the selected core library.
        /// Failed lookups leave the accessor retryable after the caller corrects the native path.
        /// </summary>
        internal static H5DLLImporter Instance => LazyInitializer.EnsureInitialized(ref instance, static () => new H5DLLImporter())!;

        /// <summary>
        /// Retains the core library handle used to read native globals.
        /// </summary>
        private readonly IntPtr handle;
        private readonly ConcurrentDictionary<string, IntPtr> addresses = new ConcurrentDictionary<string, IntPtr>();
        private readonly IntPtr initialized;
        private readonly IntPtr terminating;

        /// <summary>
        /// Resolves the initialization flags on the selected core without reading any predefined identifiers.
        /// </summary>
        private H5DLLImporter()
        {
            handle = NativeDependencies.GetLibraryHandle(false);

            initialized = GetAddress("H5_libinit_g");
            terminating = GetAddress("H5_libterm_g");
        }

        /// <summary>
        /// Gets the address of a required exported native global.
        /// </summary>
        /// <param name="name">The exported symbol name.</param>
        /// <returns>The address of the exported global.</returns>
        public IntPtr GetAddress(string name) => NativeLibrary.GetExport(handle, name);

        /// <summary>
        /// Attempts to get the address of an exported native global.
        /// </summary>
        /// <param name="name">The exported symbol name.</param>
        /// <param name="address">Receives the symbol address when found.</param>
        /// <returns>True if the symbol exists; otherwise false.</returns>
        public bool GetAddress(string name, out IntPtr address) => NativeLibrary.TryGetExport(handle, name, out address);

        /// <summary>
        /// Reads an identifier that is not cached, reinitializing HDF5 first so the value is valid after H5.close.
        /// </summary>
        /// <param name="name">The exported identifier symbol name.</param>
        /// <returns>The native identifier value.</returns>
        public long GetCurrentHid(string name)
        {
            // Follow H5OPEN, including during native shutdown callbacks.
            if (Marshal.ReadByte(initialized) == 0 && Marshal.ReadByte(terminating) == 0 && H5.open() < 0)
            {
                throw new InvalidOperationException("HDF5 initialization failed.");
            }

            if (!addresses.TryGetValue(name, out var address))
            {
                address = addresses.GetOrAdd(name, GetAddress(name));
            }

            return Marshal.ReadInt64(address);
        }
    }
}
