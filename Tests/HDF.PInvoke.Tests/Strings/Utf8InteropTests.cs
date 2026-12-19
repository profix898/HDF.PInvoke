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
