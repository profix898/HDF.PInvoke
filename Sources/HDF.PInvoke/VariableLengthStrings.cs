using System;
using System.Runtime.InteropServices;
using System.Text;

namespace HDF.PInvoke
{
    public partial class H5T
    {
        /// <summary>Creates a variable-length UTF-8 string datatype for datasets and attributes.</summary>
        /// <returns>A new datatype identifier to close with <see cref="close"/>, or a negative value on failure.</returns>
        public static long create_variable_utf8_string()
        {
            long type = copy(C_S1);
            if (type < 0)
            {
                return type;
            }

            // Transfer ownership only after both datatype properties have been set.
            bool configured = false;
            try
            {
                configured = set_size(type, VARIABLE) >= 0 && set_cset(type, cset_t.UTF8) >= 0;
                return configured ? type : -1;
            }
            finally
            {
                if (!configured)
                {
                    using (ErrorScope.Preserve()) close(type);
                }
            }
        }
    }

    public partial class H5D
    {
        /// <summary>Reads one variable-length UTF-8 string from a scalar dataset.</summary>
        /// <param name="dataset">Open dataset with an HDF5 scalar dataspace.</param>
        /// <param name="value">Decoded text, or null for a stored null string or native failure.</param>
        /// <returns>A nonnegative status on success, including a stored null, or a negative status on failure.</returns>
        /// <exception cref="ArgumentException">The dataspace is not scalar.</exception>
        /// <exception cref="DecoderFallbackException">The stored string contains invalid UTF-8.</exception>
        public static int read_utf8_string(long dataset, out string? value) =>
            VariableLengthStrings.ReadScalar(dataset, false, out value);

        /// <summary>Writes one variable-length UTF-8 string to a scalar dataset.</summary>
        /// <param name="dataset">Open dataset with an HDF5 scalar dataspace.</param>
        /// <param name="value">Text to store. A null string is distinct from an empty string.</param>
        /// <returns>A nonnegative status on success or a negative status on native failure.</returns>
        /// <exception cref="ArgumentException">The dataspace is not scalar, or the string contains an embedded NUL, invalid UTF-16 or characters an ASCII datatype cannot store.</exception>
        public static int write_utf8_string(long dataset, string? value) =>
            VariableLengthStrings.Transfer(dataset, false, new[] { value }, out _, scalar: true);

        /// <summary>Reads an entire variable-length UTF-8 dataset in row-major order. Returns a negative status on native failure.</summary>
        /// <param name="dataset">Open dataset identifier.</param>
        /// <param name="values">Decoded strings on success, or null on native failure.</param>
        /// <exception cref="DecoderFallbackException">A stored string contains invalid UTF-8.</exception>
        /// <returns>A nonnegative status on success or a negative native error code.</returns>
        public static int read_utf8_strings(long dataset, out string?[]? values) =>
            VariableLengthStrings.Transfer(dataset, false, null, out values);

        /// <summary>Writes one UTF-8 string per dataset element. Null entries represent native null pointers.</summary>
        /// <param name="dataset">Open dataset identifier.</param>
        /// <param name="values">Strings in row-major order, one per extent element.</param>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        /// <exception cref="ArgumentException">The array has the wrong length, or a string contains an embedded NUL, invalid UTF-16 or characters an ASCII datatype cannot store.</exception>
        /// <returns>A nonnegative status on success or a negative native error code.</returns>
        public static int write_utf8_strings(long dataset, string?[] values) =>
            VariableLengthStrings.Transfer(dataset, false, values ?? throw new ArgumentNullException(nameof(values)), out _);
    }

    public partial class H5A
    {
        /// <summary>Reads one variable-length UTF-8 string from a scalar attribute.</summary>
        /// <param name="attribute">Open attribute with an HDF5 scalar dataspace.</param>
        /// <param name="value">Decoded text, or null for a stored null string or native failure.</param>
        /// <returns>A nonnegative status on success, including a stored null, or a negative status on failure.</returns>
        /// <exception cref="ArgumentException">The dataspace is not scalar.</exception>
        /// <exception cref="DecoderFallbackException">The stored string contains invalid UTF-8.</exception>
        public static int read_utf8_string(long attribute, out string? value) =>
            VariableLengthStrings.ReadScalar(attribute, true, out value);

        /// <summary>Writes one variable-length UTF-8 string to a scalar attribute.</summary>
        /// <param name="attribute">Open attribute with an HDF5 scalar dataspace.</param>
        /// <param name="value">Text to store. A null string is distinct from an empty string.</param>
        /// <returns>A nonnegative status on success or a negative status for read-only access or native failure.</returns>
        /// <exception cref="ArgumentException">The dataspace is not scalar, or the string contains an embedded NUL, invalid UTF-16 or characters an ASCII datatype cannot store.</exception>
        public static int write_utf8_string(long attribute, string? value) =>
            VariableLengthStrings.Transfer(attribute, true, new[] { value }, out _, scalar: true);

        /// <summary>Reads an entire variable-length UTF-8 attribute in row-major order. Returns a negative status on native failure.</summary>
        /// <param name="attribute">Open attribute identifier.</param>
        /// <param name="values">Decoded strings on success, or null on native failure.</param>
        /// <exception cref="DecoderFallbackException">A stored string contains invalid UTF-8.</exception>
        /// <returns>A nonnegative status on success or a negative native error code.</returns>
        public static int read_utf8_strings(long attribute, out string?[]? values) =>
            VariableLengthStrings.Transfer(attribute, true, null, out values);

        /// <summary>Writes one UTF-8 string per attribute element. Null entries represent native null pointers.</summary>
        /// <param name="attribute">Open attribute identifier.</param>
        /// <param name="values">Strings in row-major order, one per extent element.</param>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        /// <exception cref="ArgumentException">The array has the wrong length, or a string contains an embedded NUL, invalid UTF-16 or characters an ASCII datatype cannot store.</exception>
        /// <returns>A nonnegative status on success or a negative status for read-only access or native failure.</returns>
        public static int write_utf8_strings(long attribute, string?[] values) =>
            VariableLengthStrings.Transfer(attribute, true, values ?? throw new ArgumentNullException(nameof(values)), out _);
    }

    /// <summary>Owns temporary pointer arrays for synchronous whole-object string transfers.</summary>
    internal readonly unsafe ref partial struct VariableLengthStrings
    {
        /// <summary>Identifies the active buffer. A default transfer reads into a new array.</summary>
        private enum TransferMode
        {
            ReadArray,
            WriteStrings,
#if NET8_0_OR_GREATER
            ReadSpan,
            Visit,
            WriteBytes,
#endif
        }

        /// <summary>Rejects malformed input during encoding and decoding.</summary>
        private static readonly UTF8Encoding Encoding = StrictUtf8.Encoding;

        /// <summary>Unwraps a single value after the shared transfer has reclaimed native storage.</summary>
        internal static int ReadScalar(long id, bool attribute, out string? value)
        {
            int status = Transfer(id, attribute, null, out var values, scalar: true);
            value = values?[0];
            return status;
        }

        /// <summary>Routes array transfers through the same buffer handling as span transfers.</summary>
        internal static int Transfer(long id, bool attribute, string?[]? values, out string?[]? resultValues, bool scalar = false)
        {
            VariableLengthStrings transfer = values == null ? default : new VariableLengthStrings(values: values);
            return transfer.Run(id, attribute, out resultValues, scalar);
        }

        /// <summary>Owns the temporary dataspace, memory datatype and pinned string slots for one call.</summary>
        internal int Run(long id, bool attribute, out string?[]? resultValues, bool scalar = false)
        {
            resultValues = null;
            var space = attribute ? H5A.get_space(id) : H5D.get_space(id);
            if (space < 0)
            {
                return -1;
            }

            long type = -1;
#if NET8_0_OR_GREATER
            IntPtr[]? rented = null;
#endif

            try
            {
                // Check the dataspace class before allocating buffers or performing any I/O.
                if (scalar)
                {
                    var kind = H5S.get_simple_extent_type(space);
                    if (kind == H5S.class_t.NO_CLASS)
                    {
                        return -1;
                    }

                    if (kind != H5S.class_t.SCALAR)
                    {
                        throw new ArgumentException("Expected a scalar dataspace.", attribute ? "attribute" : "dataset");
                    }
                }

                var count = scalar ? 1L : H5S.get_simple_extent_npoints(space);
                if (count < 0)
                {
                    return -1;
                }

                if (mode == TransferMode.WriteStrings && source!.Length != count)
                {
                    throw new ArgumentException("Supply one string per dataspace element.", "values");
                }

#if NET8_0_OR_GREATER
                if (mode == TransferMode.ReadSpan && destination.Length != count)
                {
                    throw new ArgumentException("Supply one destination slot per dataspace element.", nameof(destination));
                }
#endif

                type = CreateMemoryType(id, attribute, out var ascii);
                if (type < 0)
                {
                    return -1;
                }

#if NET8_0_OR_GREATER
                if (mode == TransferMode.WriteBytes)
                {
                    return WriteBytes(id, attribute, type, space, ascii);
                }
#endif

                // Even an empty transfer receives a valid pointer to a zeroed slot.
                int length = Math.Max(1, checked((int)count));
#if NET8_0_OR_GREATER
                // Bound stack use to 1 KiB. A rented buffer can contain stale non-null addresses.
                Span<IntPtr> pointers = length <= 128
                    ? stackalloc IntPtr[length]
                    : (rented = System.Buffers.ArrayPool<IntPtr>.Shared.Rent(length)).AsSpan(0, length);
                pointers.Clear();
#else
                var pointers = new IntPtr[length];
#endif
                fixed (IntPtr* slots = pointers)
                {
                    if (mode == TransferMode.WriteStrings)
                    {
                        return WriteStrings(id, attribute, type, space, slots, scalar, ascii);
                    }

                    var buffer = (IntPtr)slots;
                    if (!attribute)
                    {
                        return ReadDataset(id, type, space, slots, (int)count, out resultValues);
                    }

                    var status = H5A.read(id, type, buffer);
                    if (status < 0)
                    {
                        return status;
                    }

                    string?[]? decoded;

                    try
                    {
                        decoded = Decode(slots, (int)count);
                    }
                    finally
                    {
                        status = H5T.reclaim(type, space, H5P.DEFAULT, buffer);
                    }

                    if (status >= 0)
                    {
                        resultValues = decoded;
                    }

                    return status;
                }
            }
            finally
            {
#if NET8_0_OR_GREATER
                if (rented != null)
                {
                    System.Buffers.ArrayPool<IntPtr>.Shared.Return(rented, clearArray: true);
                }
#endif
                using (ErrorScope.Preserve())
                {
                    if (type >= 0)
                    {
                        H5T.close(type);
                    }

                    H5S.close(space);
                }
            }
        }

        /// <summary>Describes text that the stored character set cannot represent.</summary>
        private const string AsciiOnly = "The stored datatype is ASCII. Use only ASCII characters or create the object with a UTF-8 datatype.";

        /// <summary>Creates a variable-length string type with the stored character set, since HDF5 does not convert between ASCII and UTF-8.</summary>
        private static long CreateMemoryType(long id, bool attribute, out bool ascii)
        {
            ascii = false;
            var stored = attribute ? H5A.get_type(id) : H5D.get_type(id);
            if (stored < 0)
            {
                return -1;
            }

            // A variable-length string already has the required pointer layout and character set.
            // Transfer its owned identifier to Run, which closes it after I/O and reclamation.
            bool reuse = false;
            try
            {
                int variable = H5T.is_variable_str(stored);
                if (variable < 0)
                {
                    return -1;
                }

                // Fixed-width strings still need the same character-set checks before conversion.
                var kind = variable > 0 ? H5T.class_t.STRING : H5T.get_class(stored);
                if (kind == H5T.class_t.NO_CLASS)
                {
                    return -1;
                }

                if (kind == H5T.class_t.STRING)
                {
                    var charset = H5T.get_cset(stored);
                    if (charset == H5T.cset_t.ERROR)
                    {
                        return -1;
                    }

                    ascii = charset == H5T.cset_t.ASCII;
                }

                if (variable > 0)
                {
                    reuse = true;
                    return stored;
                }
            }
            finally
            {
                if (!reuse)
                {
                    using (ErrorScope.Preserve()) H5T.close(stored);
                }
            }

            // Never use a fixed-size or non-string file type with the pointer table.
            long type = H5T.create_variable_utf8_string();
            if (type >= 0 && ascii && H5T.set_cset(type, H5T.cset_t.ASCII) < 0)
            {
                using (ErrorScope.Preserve()) H5T.close(type);
                return -1;
            }

            return type;
        }

        /// <summary>Encodes the source strings into one pinned arena for the native write.</summary>
        private int WriteStrings(long id, bool attribute, long type, long space, IntPtr* slots, bool scalar, bool ascii)
        {
            var values = source!;
            var capacity = 1;
            foreach (var value in values)
            {
                if (value == null) continue;

                capacity = checked(capacity + Encoding.GetByteCount(value) + 1);
            }

            // Pin a single arena until HDF5 has consumed every string pointer.
            var bytes = new byte[capacity];
            fixed (byte* arena = bytes)
            {
                // Zero-initialized storage supplies the terminators and preserves null slots.
                var position = 0;
                for (var i = 0; i < values.Length; i++)
                {
                    var value = values[i];
                    if (value == null) continue;
                    if (value.IndexOf('\0') >= 0)
                    {
                        throw new ArgumentException("HDF5 strings cannot contain NUL.", scalar ? "value" : nameof(values));
                    }

                    var end = checked(position + Encoding.GetBytes(value, 0, value.Length, bytes, position));

                    // Always reserve the terminator, even if a caller replaces an array element after sizing.
                    if (end >= bytes.Length)
                    {
                        throw new ArgumentException("The input changed while encoding the strings.", nameof(values));
                    }

                    // Only ASCII characters encode to a single UTF-8 byte each.
                    if (ascii && end - position != value.Length)
                    {
                        throw new ArgumentException(AsciiOnly, scalar ? "value" : nameof(values));
                    }

                    slots[i] = (IntPtr)(arena + position);
                    position = end + 1;
                }

                return WriteBuffer(id, attribute, type, space, (IntPtr)slots);
            }
        }

        /// <summary>Checks write access before HDF5 can discard the cached variable-length attribute value.</summary>
        private static int WriteBuffer(long id, bool attribute, long type, long space, IntPtr buffer)
        {
            if (!attribute)
            {
                return H5D.write(id, type, space, H5S.ALL, H5P.DEFAULT, buffer);
            }

            // H5Awrite can clear the live attribute before conversion fails on a read-only file.
            long file = H5I.get_file_id(id);
            if (file < 0)
            {
                return -1;
            }

            uint intent = 0;
            try
            {
                if (H5F.get_intent(file, ref intent) < 0)
                {
                    return -1;
                }

                if ((intent & H5F.ACC_RDWR) == 0)
                {
                    return ErrorScope.Fail("The file is open for reading only.");
                }
            }
            finally
            {
                using (ErrorScope.Preserve()) H5F.close(file);
            }

            return H5A.write(id, type, buffer);
        }

        /// <summary>Tracks allocations independently of the result slots, which can be incomplete after a failed read.</summary>
        private int ReadDataset(long dataset, long type, long space, IntPtr* pointers, int count, out string?[]? values)
        {
            values = null;
            var transfer = H5P.create(H5P.DATASET_XFER);
            if (transfer < 0)
            {
                return -1;
            }

            IntPtr head = IntPtr.Zero;

            try
            {
                // The private transfer list never escapes this read and both callbacks are static roots.
                if (H5P.set_vlen_mem_manager_native(transfer, Allocate, (IntPtr)(&head), DeferFree, IntPtr.Zero) < 0)
                {
                    return -1;
                }

                var status = H5D.read(dataset, type, space, H5S.ALL, transfer, (IntPtr)pointers);
                if (status >= 0)
                {
                    values = Decode(pointers, count);
                }

                return status;
            }
            finally
            {
                using (ErrorScope.Preserve()) H5P.close(transfer);

                // Free every allocation even when decoding or a visitor throws.
                while (head != IntPtr.Zero)
                {
                    var block = head;
                    head = Marshal.ReadIntPtr(block);
                    Marshal.FreeHGlobal(block);
                }
            }
        }

        /// <summary>Root the native allocator and release callback for the lifetime of the binding.</summary>
        private static readonly H5MM.allocate_t Allocate = AllocateBlock;
        private static readonly H5MM.free_t DeferFree = DeferRelease;

        /// <summary>Prepends an ownership header of two pointer widths to each native string allocation.</summary>
        private static IntPtr AllocateBlock(IntPtr size, IntPtr context)
        {
            var length = size.ToInt64();
            if (length < 0 || length > long.MaxValue - 2 * IntPtr.Size)
            {
                return IntPtr.Zero;
            }

            try
            {
                var block = Marshal.AllocHGlobal(new IntPtr(checked(length + 2 * IntPtr.Size)));
                // Workers may allocate concurrently during a chunked read.
                ref var head = ref *(IntPtr*)context;
                IntPtr previous;
                do
                {
                    previous = System.Threading.Volatile.Read(ref head);
                    Marshal.WriteIntPtr(block, previous);
                } while (System.Threading.Interlocked.CompareExchange(ref head, block, previous) != previous);

                return IntPtr.Add(block, 2 * IntPtr.Size);
            }
            catch (OutOfMemoryException)
            {
                return IntPtr.Zero;
            }
            catch (OverflowException)
            {
                return IntPtr.Zero;
            }
        }

        /// <summary>The synchronous read releases every block together after decoding or native failure.</summary>
        private static void DeferRelease(IntPtr _, IntPtr _1)
        {
        }
    }
}
