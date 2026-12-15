using System;

namespace HDF.PInvoke
{
    /// <summary>Validates array and span lengths before native calls that receive only an address.</summary>
    internal static class BufferCapacity
    {
        /// <summary>Empty optional buffers pin to null and request no output.</summary>
        internal static void Require(int length, ulong required, string parameter, bool optional = false)
        {
            if (!(optional && length == 0) && (ulong)length < required)
            {
                throw new ArgumentException("The buffer is smaller than the native operation requires.", parameter);
            }
        }
    }
}
