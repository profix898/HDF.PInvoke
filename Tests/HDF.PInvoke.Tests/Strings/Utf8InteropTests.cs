using System;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks UTF-8 transfer boundaries, failure recovery and native pointer ownership.</summary>
    [TestClass]
    [TestCategory("Strings")]
    public unsafe class Utf8InteropTests
    {
        /// <summary>Creates a dataset or file attribute with the same variable-length string datatype.</summary>
        private static long Create(TestFile file, bool attribute, long type, long space) =>
            attribute ? file.Own(H5A.create(file.Id, "words", type, space), H5A.close) : file.Create(type, space);

#if NET8_0_OR_GREATER && !HDF_LEGACY
        /// <summary>Visitor failures must unwind both pooled storage and native allocations before a retry.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void PooledVisitorFailureIsRecoverable(bool attribute)
        {
            using var f = new TestFile();
            var words = new string[257];
            Array.Fill(words, "Grüße 東京");
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long id = Create(f, attribute, type, f.Space((ulong)words.Length));
            Check(attribute ? H5A.write_utf8_strings(id, words) : H5D.write_utf8_strings(id, words));

            int calls = 0;
            void Visit(long index, ReadOnlySpan<byte> text, bool missing)
            {
                calls++;
                if (index == 129) throw new OperationCanceledException();
            }

            for (int attempt = 0; attempt < 3; attempt++)
            {
                calls = 0;
                Assert.ThrowsExactly<OperationCanceledException>(() =>
                    attribute ? H5A.read_utf8_strings(id, Visit) : H5D.read_utf8_strings(id, Visit));
                Assert.AreEqual(130, calls);
                Check(attribute ? H5A.read_utf8_strings(id, out var actual) : H5D.read_utf8_strings(id, out actual));
                CollectionAssert.AreEqual(words, actual);
            }
        }
#endif

        /// <summary>Reject the first, middle or final native allocation and retry on the same transfer list.</summary>
        [TestMethod]
        [DataRow(1)]
        [DataRow(65)]
        [DataRow(129)]
        public void AllocationFailurePreservesDiagnosticsAndAllowsRetry(int failAt)
        {
            using var f = new TestFile();
            const int count = 129;
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space(count);
            long dataset = f.Create(type, space);
            var expected = new string[count];
            for (int i = 0; i < count; i++) expected[i] = "東京" + i;
            Check(H5D.write_utf8_strings(dataset, expected));

            // Own every block independently. HDF5 may leave incomplete output slots after a failure.
            long transfer = f.List(H5P.DATASET_XFER);
            var blocks = new IntPtr[count];
            int attempts = 0, releases = 0;
            IntPtr Allocate(IntPtr size, IntPtr state)
            {
                int slot = System.Threading.Interlocked.Increment(ref attempts) - 1;
                if (slot + 1 == failAt || slot >= count) return IntPtr.Zero;
                try
                {
                    return blocks[slot] = Marshal.AllocHGlobal(size);
                }
                catch (OutOfMemoryException)
                {
                    return IntPtr.Zero;
                }
            }

            // Defer freeing to the owner, even if the native conversion stops partway through.
            void Release(IntPtr pointer, IntPtr state) => System.Threading.Interlocked.Increment(ref releases);
            Check(H5P.set_vlen_mem_manager(transfer, Allocate, IntPtr.Zero, Release, IntPtr.Zero));
            for (int pass = 0; pass < 2; pass++)
            {
                attempts = releases = 0;
                var pointers = new IntPtr[count];
                try
                {
                    fixed (IntPtr* slots = pointers)
                    {
                        int status = H5D.read(dataset, type, space, H5S.ALL, transfer, (IntPtr)slots);
                        if (pass == 0)
                        {
                            Assert.IsTrue(status < 0);
                            Assert.AreEqual(failAt, attempts);
                            bool allocationError = false;
                            Check(H5E.walk(H5E.DEFAULT, H5E.direction_t.H5E_WALK_UPWARD,
                                (uint _, ref H5E.error_t error, IntPtr _) =>
                                {
                                    allocationError |= error.desc.Contains("allocation routine failed");
                                    return 0;
                                }, IntPtr.Zero));
                            Assert.IsTrue(allocationError);
                            failAt = 0;
                        }
                        else
                        {
                            Check(status);
                            Assert.AreEqual(count, attempts);
                            for (int i = 0; i < count; i++)
                            {
                                byte[] bytes = Encoding.UTF8.GetBytes(expected[i] + "\0");
                                var actual = new byte[bytes.Length];
                                Marshal.Copy(pointers[i], actual, 0, actual.Length);
                                CollectionAssert.AreEqual(bytes, actual);
                            }
                            Check(H5T.reclaim(type, space, transfer, (IntPtr)slots));
                            Assert.AreEqual(count, releases);
                        }
                    }
                }
                finally
                {
                    foreach (var block in blocks) Marshal.FreeHGlobal(block);
                    Array.Clear(blocks, 0, count);
                }
            }

            Check(H5D.read_utf8_strings(dataset, out var recovered));
            CollectionAssert.AreEqual(expected, recovered);
        }

        /// <summary>A decoder fails on the second chunk after native allocation has begun. Retrying must read all values.</summary>
        [TestMethod]
        public void PartialDatasetReadCanBeRetried()
        {
            const H5Z.filter_t filter = (H5Z.filter_t)32297;
            int reads = 0;
            var descriptor = new H5Z.class_t
            {
                version = H5Z.CLASS_T_VERS_3,
                id = filter,
                name = "read-failure",
                encoder_present = 1,
                decoder_present = 1,
                can_apply = (_, _, _) => 1,
                filter = (flags, _, _, bytes, _, _) =>
                    (flags & H5Z.FLAG_REVERSE) != 0 && ++reads == 2 ? IntPtr.Zero : bytes
            };
            Check(H5Z.register(ref descriptor));
            try
            {
                using var f = new TestFile();
                long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
                long properties = f.List(H5P.DATASET_CREATE);
                Check(H5P.set_chunk(properties, 1, new ulong[] { 128 }));
                Check(H5P.set_filter(properties, filter, 0, IntPtr.Zero, null));
                long dataset = f.Create(type, f.Space(256), properties);
                var words = new string[256];
                for (int i = 0; i < words.Length; i++) words[i] = "東京" + i;
                Check(H5D.write_utf8_strings(dataset, words));
                f.Reopen();

                dataset = f.Open();
                Assert.IsTrue(H5D.read_utf8_strings(dataset, out var failed) < 0);
                Assert.IsNull(failed);
                Assert.AreEqual(2, reads);
                Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
                Check(H5D.read_utf8_strings(dataset, out var actual));
                CollectionAssert.AreEqual(words, actual);
            }
            finally
            {
                Check(H5Z.unregister(filter));
            }
        }

        /// <summary>Reuses slot storage across writes, including null pointers and failed encodings.</summary>
        [TestMethod]
        [DataRow(false, 128)]
        [DataRow(false, 129)]
        [DataRow(true, 128)]
        [DataRow(true, 129)]
        public void RepeatedTransfersResetSlots(bool attribute, int count)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long id = Create(f, attribute, type, f.Space((ulong)count));
            var words = new string[count];
            int Write() => attribute ? H5A.write_utf8_strings(id, words) : H5D.write_utf8_strings(id, words);

            for (int i = 0; i < count; i++) words[i] = "東京";
            Check(Write());
            words[count - 1] = "bad\0text";
            Assert.ThrowsExactly<ArgumentException>(() => Write());

            Array.Clear(words, 0, count);
            words[1] = string.Empty;
            words[count - 2] = "Grüße";
            Check(Write());
            Check(attribute ? H5A.read_utf8_strings(id, out var actual) : H5D.read_utf8_strings(id, out actual));
            CollectionAssert.AreEqual(words, actual);
        }

        /// <summary>Closed identifiers and read-only files must report failures without changing stored text.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void FailedTransfersPreserveText(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long id = Create(f, attribute, type, f.Space());
            int Write(long target, string value) => attribute ? H5A.write_utf8_string(target, value) : H5D.write_utf8_string(target, value);
            int Read(long target, out string value) => attribute ? H5A.read_utf8_string(target, out value) : H5D.read_utf8_string(target, out value);

            int references = H5I.get_ref(f.Id);
            Check(Write(id, "東京"));
            Assert.AreEqual(references, H5I.get_ref(f.Id));

            f.Reopen();
            references = H5I.get_ref(f.Id);
            long readOnly = attribute ? f.Own(H5A.open(f.Id, "words"), H5A.close) : f.Open();
            foreach (long invalid in new[] { -1L, id })
            {
                Assert.IsTrue(Read(invalid, out var missing) < 0);
                Assert.IsNull(missing);
                Assert.IsTrue(Write(invalid, "invalid") < 0);
                Check(Read(readOnly, out var original));
                Assert.AreEqual("東京", original);
            }

            Assert.IsTrue(Write(readOnly, "replacement") < 0);
            Check(Read(readOnly, out var preserved));
            Assert.AreEqual("東京", preserved);
#if NET8_0_OR_GREATER && !HDF_LEGACY
            Assert.IsTrue((attribute ? H5A.write_utf8_string(readOnly, "new"u8) : H5D.write_utf8_string(readOnly, "new"u8)) < 0);
            Check(Read(readOnly, out var afterBytes));
            Assert.AreEqual("東京", afterBytes);
#endif
            Assert.AreEqual(references, H5I.get_ref(f.Id));

            f.Reopen();
            long reopened = attribute ? f.Own(H5A.open(f.Id, "words"), H5A.close) : f.Open();
            Check(Read(reopened, out var persisted));
            Assert.AreEqual("東京", persisted);
        }

        /// <summary>Rejects malformed data after a valid prefix and recovers on the same identifier.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void MalformedMiddleElement(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space(3);
            long id = Create(f, attribute, type, space);
            byte* good = stackalloc byte[] { 65, 0 };
            byte* bad = stackalloc byte[] { 0xff, 0 };
            IntPtr* slots = stackalloc IntPtr[] { (IntPtr)good, (IntPtr)bad, (IntPtr)good };
            Check(attribute ? H5A.write(id, type, (IntPtr)slots) : H5D.write(id, type, space, H5S.ALL, H5P.DEFAULT, (IntPtr)slots));

            int Read(out string[] result) => attribute ? H5A.read_utf8_strings(id, out result) : H5D.read_utf8_strings(id, out result);
            Assert.ThrowsExactly<DecoderFallbackException>(() => Read(out _));
#if NET8_0_OR_GREATER && !HDF_LEGACY
            string[] buffer = ["left", "-", "-", "-", "right"];
            int Fill() => attribute ? H5A.read_utf8_strings(id, buffer.AsSpan(1, 3)) : H5D.read_utf8_strings(id, buffer.AsSpan(1, 3));
            Assert.ThrowsExactly<DecoderFallbackException>(() => Fill());
            CollectionAssert.AreEqual(new[] { "left", "A", "-", "-", "right" }, buffer);

            int visits = 0;
            Utf8StringVisitor visitor = (_, _, _) => visits++;
            Assert.ThrowsExactly<DecoderFallbackException>(() =>
                attribute ? H5A.read_utf8_strings(id, visitor) : H5D.read_utf8_strings(id, visitor));
            Assert.AreEqual(1, visits);
#endif
            string[] valid = [null, "", "🌍"];
            Check(attribute ? H5A.write_utf8_strings(id, valid) : H5D.write_utf8_strings(id, valid));
            Check(Read(out var recovered));
            CollectionAssert.AreEqual(valid, recovered);
#if NET8_0_OR_GREATER && !HDF_LEGACY
            Check(Fill());
            CollectionAssert.AreEqual(new[] { "left", null, "", "🌍", "right" }, buffer);
#endif
        }

        /// <summary>Native and managed representations agree on nulls, empty strings and distinct Unicode normalizations.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void NativePointerTable(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space(4);
            long id = Create(f, attribute, type, space);
            string[] expected = ["\u00e9", "e\u0301", "", null];

            // The input bytes and table belong to the caller, including the empty string's terminator.
            byte* bytes = stackalloc byte[] { 0xc3, 0xa9, 0, 0x65, 0xcc, 0x81, 0, 0 };
            IntPtr* slots = stackalloc IntPtr[] { (IntPtr)bytes, (IntPtr)(bytes + 3), (IntPtr)(bytes + 7), IntPtr.Zero };
#if NET8_0_OR_GREATER && !HDF_LEGACY
            var table = new ReadOnlySpan<nint>(slots, 4);
            Check(attribute ? H5A.write<nint>(id, type, table) : H5D.write<nint>(id, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, table));
            int seen = 0;
            void Visit(long index, ReadOnlySpan<byte> text, bool isNull)
            {
                Assert.AreEqual((long)seen, index);
                string value = expected[seen++];
                Assert.AreEqual(value == null, isNull);
                Assert.IsTrue(text.SequenceEqual(Encoding.UTF8.GetBytes(value ?? "")));
            }

            Check(attribute ? H5A.read_utf8_strings(id, Visit) : H5D.read_utf8_strings(id, Visit));
            Assert.AreEqual(4, seen);
#else
            Check(attribute ? H5A.write(id, type, (IntPtr)slots) : H5D.write(id, type, space, H5S.ALL, H5P.DEFAULT, (IntPtr)slots));
#endif
            string[] result;
            Check(attribute ? H5A.read_utf8_strings(id, out result) : H5D.read_utf8_strings(id, out result));
            CollectionAssert.AreEqual(expected, result);

            // Reverse the order to prove that the native read sees the managed rewrite.
            Array.Reverse(expected);
            Check(attribute ? H5A.write_utf8_strings(id, expected) : H5D.write_utf8_strings(id, expected));
            IntPtr* output = stackalloc IntPtr[4];
            Check(attribute ? H5A.read(id, type, (IntPtr)output) : H5D.read(id, type, space, H5S.ALL, H5P.DEFAULT, (IntPtr)output));
            try
            {
                Assert.AreEqual(IntPtr.Zero, output[0]);
                for (int i = 1; i < expected.Length; i++)
                {
                    Assert.AreNotEqual(IntPtr.Zero, output[i]);
                    byte[] encoded = Encoding.UTF8.GetBytes(expected[i] + "\0");
                    for (int j = 0; j < encoded.Length; j++)
                        Assert.AreEqual(encoded[j], Marshal.ReadByte(output[i], j));
                }
            }
            finally
            {
                Check(H5T.reclaim(type, space, H5P.DEFAULT, (IntPtr)output));
            }
        }

        /// <summary>Exercises pointer and byte arena sizing across thousands of different string lengths.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void MixedLengthArray(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            string[] expected = new string[3072];
            for (int i = 0; i < expected.Length; i++)
            {
                expected[i] = (i % 7) switch
                {
                    0 => null,
                    1 => "",
                    2 => $"第{i}🌍",
                    _ => new string('λ', i % 127)
                };
            }

            long id = Create(f, attribute, type, f.Space((ulong)expected.Length));
            Check(attribute ? H5A.write_utf8_strings(id, expected) : H5D.write_utf8_strings(id, expected));
            string[] actual;
            Check(attribute ? H5A.read_utf8_strings(id, out actual) : H5D.read_utf8_strings(id, out actual));
            CollectionAssert.AreEqual(expected, actual);
        }

#if NET8_0_OR_GREATER && !HDF_LEGACY
        /// <summary>Round-trips exact byte counts from unmanaged memory, including the stack buffer boundary.</summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(510)]
        [DataRow(511)]
        [DataRow(512)]
        [DataRow(513)]
        [DataRow(65537)]
        public void NativeScalarBytes(int length)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space();
            long dataset = f.Create(type, space);
            long attribute = Create(f, true, type, space);
            string expected = length < 4 ? new string('a', length) : new string('a', length - 4) + "🌍";
            byte* memory = (byte*)NativeMemory.Alloc((nuint)length + 1);
            try
            {
                var bytes = new Span<byte>(memory, length);
                Assert.AreEqual(length, Encoding.UTF8.GetBytes(expected, bytes));
                memory[length] = 0xff;
                Check(H5D.write_utf8_string(dataset, bytes));
                Check(H5A.write_utf8_string(attribute, bytes));
                Assert.AreEqual((byte)0xff, memory[length]);
            }
            finally
            {
                NativeMemory.Free(memory);
            }

            Check(H5D.read_utf8_string(dataset, out var data));
            Check(H5A.read_utf8_string(attribute, out var label));
            Assert.AreEqual(expected, data);
            Assert.AreEqual(expected, label);
        }

        /// <summary>Rejects illegal sequences without overwriting existing values and preserves valid edge scalars.</summary>
        [TestMethod]
        [DataRow("C080", null)]
        [DataRow("80", null)]
        [DataRow("EDA080", null)]
        [DataRow("F4908080", null)]
        [DataRow("F09F8C", null)]
        [DataRow("EFBBBF", "\ufeff")]
        [DataRow("F48FBFBF", "\U0010ffff")]
        public void ScalarByteSequences(string hex, string expected)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space();
            long dataset = f.Create(type, space);
            long attribute = Create(f, true, type, space);
            byte[] bytes = Convert.FromHexString(hex);
            if (expected == null)
            {
                expected = "original";
                Check(H5D.write_utf8_string(dataset, expected));
                Check(H5A.write_utf8_string(attribute, expected));
                Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, bytes));
                Assert.ThrowsExactly<ArgumentException>(() => H5A.write_utf8_string(attribute, bytes));
            }
            else
            {
                Check(H5D.write_utf8_string(dataset, bytes));
                Check(H5A.write_utf8_string(attribute, bytes));
            }

            Check(H5D.read_utf8_string(dataset, out var data));
            Check(H5A.read_utf8_string(attribute, out var label));
            Assert.AreEqual(expected, data);
            Assert.AreEqual(expected, label);
        }
#endif
    }
}
