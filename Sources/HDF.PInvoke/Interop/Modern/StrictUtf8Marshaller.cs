using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HDF.PInvoke
{
    /// <summary>
    /// Marshals input strings as NUL-terminated UTF-8, rejecting embedded NULs and malformed UTF-16.
    /// </summary>
    [CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedIn, typeof(ManagedToUnmanagedIn))]
    internal static unsafe class StrictUtf8Marshaller
    {
        /// <summary>Encodes into caller-provided stack storage, falling back to native memory for long text.</summary>
        internal ref struct ManagedToUnmanagedIn
        {
            /// <summary>Points to the terminated string for the duration of the call.</summary>
            private byte* text;

            /// <summary>Indicates that the buffer is owned by this marshaller.</summary>
            private bool allocated;

            /// <summary>Gets the stack storage requested from generated code.</summary>
            public static int BufferSize => 0x100;

            /// <summary>Encodes the text, or keeps a null pointer for a null string.</summary>
            /// <param name="managed">Text to encode.</param>
            /// <param name="buffer">Stack storage that outlives the native call.</param>
            public void FromManaged(string? managed, Span<byte> buffer)
            {
                if (managed == null) return;

                StrictUtf8.RejectNul(managed);

                // A UTF-16 code unit needs at most three UTF-8 bytes. Count exactly only when that bound does not fit.
                if (managed.Length >= buffer.Length / 3)
                {
                    var required = checked(StrictUtf8.Encoding.GetByteCount(managed) + 1);
                    if (required > buffer.Length)
                    {
                        buffer = new Span<byte>(NativeMemory.Alloc((nuint)required), required);
                        allocated = true;
                    }
                }

                // Publish the address first so Free releases it if encoding throws.
                text = (byte*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(buffer));
                buffer[StrictUtf8.Encoding.GetBytes(managed, buffer)] = 0;
            }

            /// <summary>Gets the encoded text.</summary>
            public readonly byte* ToUnmanaged() => text;

            /// <summary>Releases native memory used for long text.</summary>
            public readonly void Free()
            {
                if (allocated) NativeMemory.Free(text);
            }
        }
    }
}
