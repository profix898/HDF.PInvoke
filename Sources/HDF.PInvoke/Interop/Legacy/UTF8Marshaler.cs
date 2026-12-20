using System;
using System.Runtime.InteropServices;
using System.Text;

namespace HDF.PInvoke
{
    /// <summary>
    /// Marshals NUL-terminated UTF-8 strings with explicit owned-input and borrowed-callback lifetimes.
    /// </summary>
    internal sealed class UTF8Marshaler : ICustomMarshaler
    {
        /// <summary>
        /// Allocates and releases temporary UTF-8 buffers for managed-to-native input strings.
        /// </summary>
        private static readonly UTF8Marshaler Owned = new UTF8Marshaler(false);

        /// <summary>
        /// Allocates input buffers like <see cref="Owned"/> but rejects embedded NULs and malformed UTF-16.
        /// </summary>
        private static readonly UTF8Marshaler Strict = new UTF8Marshaler(false, true);

        /// <summary>
        /// Decodes callback strings without freeing memory owned by HDF5.
        /// </summary>
        private static readonly UTF8Marshaler Borrowed = new UTF8Marshaler(true);

        /// <summary>
        /// Prevents native cleanup from freeing callback-owned memory.
        /// </summary>
        private readonly bool borrowed;

        /// <summary>
        /// Rejects text that cannot be represented exactly.
        /// </summary>
        private readonly bool strict;

        /// <summary>
        /// Selects whether native cleanup owns the marshalled buffer and whether input must convert exactly.
        /// </summary>
        private UTF8Marshaler(bool borrowed, bool strict = false)
        {
            this.borrowed = borrowed;
            this.strict = strict;
        }

        /// <summary>
        /// Selects the borrowed marshaler for callbacks, the strict marshaler for HDF5 input strings and the owned marshaler otherwise.
        /// </summary>
        public static ICustomMarshaler GetInstance(string cookie) =>
            cookie == "borrowed" ? Borrowed : cookie == "strict" ? Strict : Owned;

        /// <summary>
        /// Leaves managed strings to the garbage collector because no managed cleanup is required.
        /// </summary>
        public void CleanUpManagedData(object value)
        {
        }

        /// <summary>
        /// Frees an owned temporary buffer while leaving borrowed native memory untouched.
        /// </summary>
        public void CleanUpNativeData(IntPtr value)
        {
            if (!borrowed)
            {
                Marshal.FreeHGlobal(value);
            }
        }

        /// <summary>
        /// Reports variable-sized native data as required by the custom-marshaler contract.
        /// </summary>
        public int GetNativeDataSize() => -1;

        /// <summary>
        /// Encodes a string into an owned NUL-terminated UTF-8 allocation, preserving null pointers.
        /// </summary>
        public unsafe IntPtr MarshalManagedToNative(object? value)
        {
            if (value == null)
            {
                return IntPtr.Zero;
            }

            if (!(value is string text))
            {
                throw new MarshalDirectiveException("Expected a UTF-8 string.");
            }

            if (strict)
            {
                StrictUtf8.RejectNul(text);
            }

            var encoding = strict ? StrictUtf8.Encoding : Encoding.UTF8;
            var length = encoding.GetByteCount(text);
            var buffer = Marshal.AllocHGlobal(checked(length + 1));

            try
            {
                // Encode directly into native memory without a temporary string or byte array.
                fixed (char* characters = text)
                {
                    encoding.GetBytes(characters, text.Length, (byte*)buffer, length);
                }

                Marshal.WriteByte(buffer, length, 0);

                return buffer;
            }
            catch
            {
                Marshal.FreeHGlobal(buffer);
                throw;
            }
        }

        /// <summary>
        /// Decodes a borrowed NUL-terminated UTF-8 pointer without taking ownership of its memory.
        /// </summary>
        public unsafe object? MarshalNativeToManaged(IntPtr value)
        {
            if (value == IntPtr.Zero)
            {
                return null;
            }

            var bytes = (byte*)value;
            var length = 0;

            while (bytes[length] != 0)
            {
                length = checked(length + 1);
            }

            return Encoding.UTF8.GetString(bytes, length);
        }
    }
}
