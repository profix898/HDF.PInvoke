using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;

namespace HDF.PInvoke
{
    /// <summary>Processes one borrowed UTF-8 string during a synchronous dataset or attribute read.</summary>
    /// <param name="index">Zero-based element index in row-major order.</param>
    /// <param name="utf8">UTF-8 bytes without a terminator. Valid only for this invocation.</param>
    /// <param name="isNull">True for a null string. Both null and empty strings have zero bytes.</param>
    /// <remarks>Copy bytes that must outlive the call. Keep HDF5 open until the entire read returns.</remarks>
    public delegate void Utf8StringVisitor(long index, ReadOnlySpan<byte> utf8, bool isNull);

    public partial class H5D
    {
        /// <summary>Visits each variable-length UTF-8 string in a dataset without allocating managed strings.</summary>
        /// <param name="dataset">Open dataset identifier.</param>
        /// <param name="visitor">Synchronous visitor in row-major order. Exceptions propagate after cleanup.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentNullException">The visitor is null.</exception>
        /// <exception cref="DecoderFallbackException">A stored string contains invalid UTF-8.</exception>
        public static int read_utf8_strings(long dataset, Utf8StringVisitor visitor) =>
            new VariableLengthStrings(visitor).Run(dataset, false, out _);

        /// <summary>Decodes a variable-length UTF-8 dataset into an existing span in row-major order.</summary>
        /// <param name="dataset">Open dataset identifier.</param>
        /// <param name="destination">Exactly one slot per element. A decoding error may leave earlier slots populated.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentException">The destination length differs from the element count.</exception>
        /// <exception cref="DecoderFallbackException">A stored string contains invalid UTF-8.</exception>
        public static int read_utf8_strings(long dataset, Span<string?> destination) =>
            new VariableLengthStrings(destination).Run(dataset, false, out _);

        /// <summary>Writes a span of strings to a variable-length UTF-8 dataset in row-major order.</summary>
        /// <param name="dataset">Open dataset identifier.</param>
        /// <param name="values">Exactly one string per element. Null strings remain distinct from empty strings.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentException">The length differs from the element count or a string contains NUL, invalid UTF-16 or characters an ASCII datatype cannot store.</exception>
        public static int write_utf8_strings(long dataset, ReadOnlySpan<string?> values) =>
            new VariableLengthStrings(values).Run(dataset, false, out _);

        /// <summary>Writes a single UTF-8 byte sequence to a scalar dataset.</summary>
        /// <param name="dataset">Open scalar dataset identifier.</param>
        /// <param name="utf8">Valid UTF-8 without a terminator. An empty span stores an empty string.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentException">The dataspace is not scalar or the bytes contain NUL, invalid UTF-8 or characters an ASCII datatype cannot store.</exception>
        [OverloadResolutionPriority(-1)]
        public static int write_utf8_string(long dataset, ReadOnlySpan<byte> utf8) =>
            new VariableLengthStrings(utf8).Run(dataset, false, out _, scalar: true);
    }

    public partial class H5A
    {
        /// <summary>Visits each variable-length UTF-8 string in an attribute without allocating managed strings.</summary>
        /// <param name="attribute">Open attribute identifier.</param>
        /// <param name="visitor">Synchronous visitor in row-major order. Exceptions propagate after cleanup.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentNullException">The visitor is null.</exception>
        /// <exception cref="DecoderFallbackException">A stored string contains invalid UTF-8.</exception>
        public static int read_utf8_strings(long attribute, Utf8StringVisitor visitor) =>
            new VariableLengthStrings(visitor).Run(attribute, true, out _);

        /// <summary>Decodes a variable-length UTF-8 attribute into an existing span in row-major order.</summary>
        /// <param name="attribute">Open attribute identifier.</param>
        /// <param name="destination">Exactly one slot per element. A decoding error may leave earlier slots populated.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentException">The destination length differs from the element count.</exception>
        /// <exception cref="DecoderFallbackException">A stored string contains invalid UTF-8.</exception>
        public static int read_utf8_strings(long attribute, Span<string?> destination) =>
            new VariableLengthStrings(destination).Run(attribute, true, out _);

        /// <summary>Writes a span of strings to a variable-length UTF-8 attribute in row-major order.</summary>
        /// <param name="attribute">Open attribute identifier.</param>
        /// <param name="values">Exactly one string per element. Null strings remain distinct from empty strings.</param>
        /// <returns>A nonnegative status on success or a negative status for read-only access or native failure.</returns>
        /// <exception cref="ArgumentException">The length differs from the element count or a string contains NUL, invalid UTF-16 or characters an ASCII datatype cannot store.</exception>
        public static int write_utf8_strings(long attribute, ReadOnlySpan<string?> values) =>
            new VariableLengthStrings(values).Run(attribute, true, out _);

        /// <summary>Writes a single UTF-8 byte sequence to a scalar attribute.</summary>
        /// <param name="attribute">Open scalar attribute identifier.</param>
        /// <param name="utf8">Valid UTF-8 without a terminator. An empty span stores an empty string.</param>
        /// <returns>A nonnegative status on success or a negative status for read-only access or native failure.</returns>
        /// <exception cref="ArgumentException">The dataspace is not scalar or the bytes contain NUL, invalid UTF-8 or characters an ASCII datatype cannot store.</exception>
        [OverloadResolutionPriority(-1)]
        public static int write_utf8_string(long attribute, ReadOnlySpan<byte> utf8) =>
            new VariableLengthStrings(utf8).Run(attribute, true, out _, scalar: true);
    }

    internal readonly unsafe ref partial struct VariableLengthStrings
    {
        private readonly TransferMode mode;
        private readonly ReadOnlySpan<string?> source;
        private readonly Span<string?> destination;
        private readonly Utf8StringVisitor? visitor;
        private readonly ReadOnlySpan<byte> utf8;

        /// <summary>Borrows the source until the synchronous write completes.</summary>
        internal VariableLengthStrings(ReadOnlySpan<string?> values)
        {
            mode = TransferMode.WriteStrings;
            source = values;
        }

        /// <summary>Distinguishes an empty destination from an allocating read.</summary>
        internal VariableLengthStrings(Span<string?> destination)
        {
            mode = TransferMode.ReadSpan;
            this.destination = destination;
        }

        /// <summary>Keeps the visitor on the managed side of the native read.</summary>
        internal VariableLengthStrings(Utf8StringVisitor visitor)
        {
            mode = TransferMode.Visit;
            this.visitor = visitor ?? throw new ArgumentNullException(nameof(visitor));
        }

        /// <summary>Distinguishes an empty UTF-8 string from a native null pointer.</summary>
        internal VariableLengthStrings(ReadOnlySpan<byte> utf8)
        {
            mode = TransferMode.WriteBytes;
            this.utf8 = utf8;
        }

        /// <summary>Terminates a private copy so a slice never requires reading past its end.</summary>
        private int WriteBytes(long id, bool attribute, long type, long space, bool ascii)
        {
            int length = checked(utf8.Length + 1);
            Span<byte> bytes = length <= 512 ? stackalloc byte[length] : new byte[length];

            // Validate the same terminated copy that will be passed to HDF5.
            utf8.CopyTo(bytes);
            bytes[^1] = 0;

            if (bytes[..^1].Contains((byte)0) || !Utf8.IsValid(bytes[..^1]))
            {
                throw new ArgumentException("Expected valid UTF-8 without NUL.", nameof(utf8));
            }

            if (ascii && !Ascii.IsValid(bytes[..^1]))
            {
                throw new ArgumentException(AsciiOnly, nameof(utf8));
            }

            fixed (byte* text = bytes)
            {
                // A scalar variable-length string still uses a one-entry pointer table.
                byte* slot = text;
                return WriteBuffer(id, attribute, type, space, (IntPtr)(&slot));
            }
        }

        /// <summary>Visits borrowed bytes or decodes directly into the selected destination.</summary>
        private string?[]? Decode(IntPtr* pointers, int count)
        {
            if (mode == TransferMode.Visit)
            {
                Visit(pointers, count, visitor!);
                return null;
            }

            var result = mode == TransferMode.ReadArray ? new string?[count] : null;
            Span<string?> output = result == null ? destination : result;

            for (int i = 0; i < count; i++)
            {
                var bytes = (byte*)pointers[i];
                output[i] = bytes == null ? null : Encoding.GetString(MemoryMarshal.CreateReadOnlySpanFromNullTerminated(bytes));
            }

            return result;
        }

        /// <summary>Validates each borrowed string before exposing it to managed code.</summary>
        private static void Visit(IntPtr* pointers, int count, Utf8StringVisitor visitor)
        {
            for (int i = 0; i < count; i++)
            {
                var bytes = MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)pointers[i]);
                if (!Utf8.IsValid(bytes))
                {
                    throw new DecoderFallbackException("The stored string contains invalid UTF-8.");
                }

                visitor(i, bytes, pointers[i] == IntPtr.Zero);
            }
        }
    }
}
