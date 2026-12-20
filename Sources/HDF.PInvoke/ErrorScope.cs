using System;
using System.Runtime.CompilerServices;
#if NETSTANDARD2_0
using NativeLibrary = HDF.PInvoke.LegacyNativeLibrary;
#else
using System.Runtime.InteropServices;
#endif

namespace HDF.PInvoke
{
    /// <summary>Keeps the HDF5 error stack intact while a wrapper releases temporary identifiers.</summary>
    /// <remarks>Most HDF5 calls clear the default stack on entry, including the close calls used for cleanup.</remarks>
    internal readonly struct ErrorScope : IDisposable
    {
        /// <summary>Holds the detached stack, or zero when there are no errors to restore.</summary>
        private readonly long stack;

        /// <summary>Takes ownership of a detached error stack until disposal.</summary>
        private ErrorScope(long stack)
        {
            this.stack = stack;
        }

        /// <summary>Detaches pending errors. A successful operation costs only one count query.</summary>
        internal static ErrorScope Preserve() =>
            new ErrorScope(H5E.get_num(H5E.DEFAULT).ToInt64() > 0 ? H5E.get_current_stack() : 0);

        /// <summary>Restores and consumes the detached stack.</summary>
        public void Dispose()
        {
            if (stack > 0) H5E.set_current_stack(stack);
        }

        /// <summary>Records why the wrapper rejected a call that never reached its native function.</summary>
        /// <returns>The negative status to return to the caller.</returns>
        internal static int Fail(string message, [CallerFilePath] string file = "", [CallerMemberName] string function = "", [CallerLineNumber] int line = 0)
        {
            H5E.clear(H5E.DEFAULT);

            // Private builds may omit the fixed-signature adapter. Keep the negative status in that case.
            if (NativeLibrary.TryGetExport(NativeDependencies.GetLibraryHandle(false), "HDFPinvoke_push_message", out _))
            {
                H5E.push(H5E.DEFAULT, System.IO.Path.GetFileName(file), function, (uint)line, H5E.ERR_CLS, H5E.ARGS, H5E.BADVALUE, message);
            }

            return -1;
        }
    }
}
