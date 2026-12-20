using System;
using System.Text;

namespace HDF.PInvoke
{
    /// <summary>Encodes managed text for native strings without silently changing it.</summary>
    internal static class StrictUtf8
    {
        /// <summary>Rejects malformed input during encoding and decoding.</summary>
        internal static readonly UTF8Encoding Encoding = new UTF8Encoding(false, true);

        /// <summary>Rejects text that a NUL-terminated native string would truncate.</summary>
        /// <exception cref="ArgumentException">The text contains an embedded NUL.</exception>
        internal static void RejectNul(string text)
        {
            if (text.IndexOf('\0') >= 0)
            {
                throw new ArgumentException("HDF5 strings cannot contain NUL.");
            }
        }
    }
}
