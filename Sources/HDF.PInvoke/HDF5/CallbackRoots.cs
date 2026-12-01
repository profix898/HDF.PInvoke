using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HDF.PInvoke
{
    // Kept free of static constructors and native imports so H5.close can release roots without reinitializing HDF5.
    /// <summary>
    /// Keeps delegates alive while native HDF5 stores their function pointers in process-wide state.
    /// </summary>
    internal static class CallbackRoots
    {
        /// <summary>Serializes changes to the managed process-exit subscription.</summary>
        private static readonly object ShutdownLock = new object();

        /// <summary>Tracks the handler installed for persistent callbacks.</summary>
        private static bool shutdownArmed;

        /// <summary>Records a successful native opt-out for the lifetime of the loaded library.</summary>
        private static bool automaticShutdownDisabled;

        /// <summary>Honors the application taking ownership of HDF5 shutdown before initialization.</summary>
        internal static void DisableAutomaticShutdown()
        {
            lock (ShutdownLock) automaticShutdownDisabled = true;
        }

        /// <summary>Closes HDF5 while the CLR can still run callbacks retained by native code.</summary>
        internal static void ArmShutdown()
        {
            lock (ShutdownLock)
            {
                if (shutdownArmed || automaticShutdownDisabled) return;

                AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
                shutdownArmed = true;
            }
        }

        /// <summary>Runs HDF5 shutdown while retained managed callbacks can still execute.</summary>
        private static void OnProcessExit(object? sender, EventArgs args)
        {
            lock (ShutdownLock)
            {
                if (!shutdownArmed) return;
            }

            H5.close();
        }

        /// <summary>Serializes event-set callback replacement and closure with updates to their managed roots.</summary>
        internal static object IdentifierLock => IdentifierTypes;

        /// <summary>Roots release callbacks by registered identifier type.</summary>
        private static readonly Dictionary<long, Tuple<Delegate>> IdentifierTypes = new Dictionary<long, Tuple<Delegate>>();

        /// <summary>
        /// Holds registrations that native HDF5 cannot report as released, such as datatype conversion functions.
        /// </summary>
        private static readonly HashSet<Delegate> Retained = new HashSet<Delegate>(new DelegateIdentity());

        /// <summary>Reuses wrappers for native error handlers across save/restore cycles.</summary>
        private static readonly Dictionary<IntPtr, H5E.auto_t> ErrorHandlers = new Dictionary<IntPtr, H5E.auto_t>();

        /// <summary>Returns the managed delegate for a borrowed native error-handler address.</summary>
        internal static H5E.auto_t GetErrorHandler(IntPtr address)
        {
            lock (IdentifierTypes)
            {
                if (!ErrorHandlers.TryGetValue(address, out var callback))
                {
                    callback = Marshal.GetDelegateForFunctionPointer<H5E.auto_t>(address);
                    ErrorHandlers.Add(address, callback);
                }

                return callback;
            }
        }

        /// <summary>Native registrations must remain callable until explicitly released.</summary>
        internal static void ValidateLifetime(Delegate? callback)
        {
#if !NETSTANDARD2_0
            if (callback == null)
            {
                return;
            }

            foreach (var target in callback.GetInvocationList())
            {
                if (typeof(H5).Assembly.IsCollectible || target.Target?.GetType().Assembly.IsCollectible == true ||
                    (RuntimeFeature.IsDynamicCodeSupported && target.Method.IsCollectible))
                {
                    throw new InvalidOperationException("Persistent HDF5 callback registrations require a non-collectible assembly load context.");
                }
            }
#endif
        }

        /// <summary>Keeps only the current insert and completion handlers for each live event set.</summary>
        private static readonly Dictionary<(long Events, bool Insert), Delegate> EventHandlers = new Dictionary<(long, bool), Delegate>();

        /// <summary>Replaces or releases the managed root for one native event-set callback.</summary>
        internal static void SetEventHandler(long events, bool insert, Delegate? callback)
        {
            lock (IdentifierTypes)
            {
                if (callback == null) EventHandlers.Remove((events, insert));
                else
                {
                    EventHandlers[(events, insert)] = callback;
                    ArmShutdown();
                }
            }
        }

        /// <summary>Native thunks belong to individual delegate instances.</summary>
        private sealed class DelegateIdentity : IEqualityComparer<Delegate>
        {
            /// <inheritdoc/>
            public bool Equals(Delegate? left, Delegate? right) => ReferenceEquals(left, right);

            /// <inheritdoc/>
            public int GetHashCode(Delegate value) => RuntimeHelpers.GetHashCode(value);
        }

        /// <summary>
        /// Updates the release callback for an identifier type. Passing null releases its root.
        /// </summary>
        internal static void SetIdentifierType(long key, Delegate? callback)
        {
            lock (IdentifierTypes)
            {
                if (callback == null)
                {
                    IdentifierTypes.Remove(key);
                }
                else
                {
                    IdentifierTypes[key] = Tuple.Create(callback);
                    ArmShutdown();
                }
            }
        }

        /// <summary>Snapshots one registration so a reused type ID cannot lose its new callback.</summary>
        internal static object? IdentifierRegistration(long key)
        {
            lock (IdentifierTypes)
            {
                return IdentifierTypes.TryGetValue(key, out var registration) ? registration : null;
            }
        }

        /// <summary>Releases the original registration when the native type identifier has not been reused.</summary>
        internal static void ReleaseIdentifierRegistration(long key, object? registration)
        {
            lock (IdentifierTypes)
            {
                if (registration != null && IdentifierTypes.TryGetValue(key, out var current) && ReferenceEquals(current, registration))
                {
                    IdentifierTypes.Remove(key);
                }
            }
        }

        /// <summary>
        /// Retains a delegate until HDF5 shuts down.
        /// </summary>
        internal static void Retain(Delegate? callback)
        {
            if (callback == null)
            {
                return;
            }

            lock (IdentifierTypes)
            {
                Retained.Add(callback);
                ArmShutdown();
            }
        }

        /// <summary>
        /// Releases every retained delegate after native shutdown has discarded the function pointers.
        /// </summary>
        internal static void Clear()
        {
            lock (ShutdownLock)
            {
                if (shutdownArmed) AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
                shutdownArmed = false;
            }

            lock (IdentifierTypes)
            {
                IdentifierTypes.Clear();
                Retained.Clear();
                ErrorHandlers.Clear();
                EventHandlers.Clear();
            }
        }
    }
}
