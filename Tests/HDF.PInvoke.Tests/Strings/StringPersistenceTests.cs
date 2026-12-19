using System;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks string ownership and encoding across dataset and attribute transfers.</summary>
    [TestClass]
    [TestCategory("Strings")]
    public unsafe class StringPersistenceTests
    {
        /// <summary>Each factory call returns an independent, mutable datatype owned by the caller.</summary>
        [TestMethod]
        public void VariableUtf8TypesAreIndependent()
        {
            using var f = new TestFile();
            long first = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long second = f.Own(H5T.create_variable_utf8_string(), H5T.close);

            Assert.AreNotEqual(first, second);
            Check(H5T.set_cset(first, H5T.cset_t.ASCII));
            Assert.IsTrue(H5T.is_variable_str(second) > 0);
            Assert.AreEqual(H5T.cset_t.UTF8, H5T.get_cset(second));
        }

        /// <summary>Scalar and array transfers share the same persisted UTF-8 representation.</summary>
        [TestMethod]
        [DataRow("Grüße 東京 🌍")]
        [DataRow("")]
        [DataRow(null)]
        public void ScalarStringsPersist(string expected)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space();
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "label", type, space), H5A.close);
            Check(H5D.write_utf8_string(dataset, expected));
            Check(H5A.write_utf8_string(attribute, expected));

            f.Reopen();
            dataset = f.Open();
            attribute = f.Own(H5A.open(dataset, "label"), H5A.close);
            Check(H5D.read_utf8_string(dataset, out var data));
            Check(H5A.read_utf8_string(attribute, out var label));
            Assert.AreEqual(expected, data);
            Assert.AreEqual(expected, label);

            Check(H5D.read_utf8_strings(dataset, out var values));
            Check(H5A.read_utf8_strings(attribute, out var labels));
            CollectionAssert.AreEqual(new[] { expected }, values);
            CollectionAssert.AreEqual(new[] { expected }, labels);
        }

        /// <summary>Rejects non-scalar shapes before native I/O, even when the extent has one point.</summary>
        [TestMethod]
        [DataRow(-1)]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        public void ScalarHelpersRequireScalarSpace(int length)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = length < 0 ? f.Own(H5S.create(H5S.class_t.NULL), H5S.close) : f.Space((ulong)length);
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "label", type, space), H5A.close);

            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, "text"));
            Assert.ThrowsExactly<ArgumentException>(() => H5A.write_utf8_string(attribute, null));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.read_utf8_string(dataset, out _));
            Assert.ThrowsExactly<ArgumentException>(() => H5A.read_utf8_string(attribute, out _));
        }

        /// <summary>Malformed text must leave the previous scalar value intact.</summary>
        [TestMethod]
        public void InvalidScalarTextPreservesData()
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space();
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "label", type, space), H5A.close);
            Check(H5D.write_utf8_strings(dataset, ["data"]));
            Check(H5A.write_utf8_strings(attribute, ["label"]));

            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, "a\0b"));
            Assert.ThrowsExactly<EncoderFallbackException>(() => H5A.write_utf8_string(attribute, "\ud800"));
            Check(H5D.read_utf8_string(dataset, out var data));
            Check(H5A.read_utf8_string(attribute, out var label));
            Assert.AreEqual("data", data);
            Assert.AreEqual("label", label);
        }

        /// <summary>Checks scalar, null, empty and multidimensional variable-length string data.</summary>
        [TestMethod]
        [DataRow("scalar")]
        [DataRow("null")]
        [DataRow("empty")]
        [DataRow("matrix")]
        [DataRow("long")]
        [DataRow("missing")]
        public void StringsPersist(string scenario)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.copy(H5T.C_S1), H5T.close);
            Check(H5T.set_size(type, H5T.VARIABLE));
            Check(H5T.set_cset(type, H5T.cset_t.UTF8));
            long space = scenario switch
            {
                "null" => f.Own(H5S.create(H5S.class_t.NULL), H5S.close),
                "empty" => f.Space(0),
                "matrix" => f.Space(2, 3),
                _ => f.Space()
            };
            string[] expected = scenario switch
            {
                "null" or "empty" => [],
                "matrix" => ["a", "", null, "東京", "e\u0301", "🌡️"],
                "long" => [new string('λ', 65537) + "🌍"],
                "missing" => [null],
                _ => ["温度"]
            };
            long dataset = f.Create(type, space);
            long attr = f.Own(H5A.create(dataset, "labels", type, space), H5A.close);
            Check(H5D.write_utf8_strings(dataset, expected));
            Check(H5A.write_utf8_strings(attr, expected));
            f.Reopen();

            dataset = f.Open();
            attr = f.Own(H5A.open(dataset, "labels"), H5A.close);
            var before = H5F.get_obj_count(f.Id, H5F.OBJ_ALL);
            for (int i = 0; i < 3; i++)
            {
                Check(H5D.read_utf8_strings(dataset, out var data));
                Check(H5A.read_utf8_strings(attr, out var labels));
                CollectionAssert.AreEqual(expected, data);
                CollectionAssert.AreEqual(expected, labels);
            }
            Assert.AreEqual(before, H5F.get_obj_count(f.Id, H5F.OBJ_ALL));
        }

#if NET8_0_OR_GREATER && !HDF_LEGACY
        /// <summary>Checks exact-size slices, row-major iteration, null slots and cleanup after visitor exceptions.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void StringSlicesAndVisitors(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space(2, 2);
            long id = attribute ? f.Own(H5A.create(f.Id, "words", type, space), H5A.close) : f.Create(type, space);
            int Write(ReadOnlySpan<string> values) => attribute ? H5A.write_utf8_strings(id, values) : H5D.write_utf8_strings(id, values);
            int Read(Span<string> values) => attribute ? H5A.read_utf8_strings(id, values) : H5D.read_utf8_strings(id, values);
            int Visit(Utf8StringVisitor visitor) => attribute ? H5A.read_utf8_strings(id, visitor) : H5D.read_utf8_strings(id, visitor);

            string[] input = ["before", "東京", "", null, "Grüße 🌍", "after"];
            string[] output = ["before", "-", "-", "-", "-", "after"];
            Check(Write(input.AsSpan(1, 4)));
            Assert.ThrowsExactly<ArgumentException>(() => Write(input.AsSpan(1, 3)));
            Assert.ThrowsExactly<ArgumentException>(() => Write(input));
            Assert.ThrowsExactly<ArgumentException>(() => Read(output.AsSpan(0, 3)));
            Assert.ThrowsExactly<ArgumentException>(() => Read(output));
            Assert.ThrowsExactly<ArgumentNullException>(() => Visit(null));
            Assert.ThrowsExactly<ArgumentException>(() => Write(["a", "b", "c", "d\0"]));
            Assert.ThrowsExactly<EncoderFallbackException>(() => Write(["a", "b", "c", "\ud800"]));

            var before = H5F.get_obj_count(f.Id, H5F.OBJ_ALL);
            foreach (int stop in new[] { 0, 2, 3 })
            {
                Assert.ThrowsExactly<InvalidOperationException>(() => Visit((index, _, _) =>
                {
                    if (index == stop) throw new InvalidOperationException();
                }));
            }

            int seen = 0;
            Check(Visit((index, bytes, isNull) =>
            {
                Assert.AreEqual((long)seen, index);
                string expected = input[++seen];
                Assert.AreEqual(expected == null, isNull);
                Assert.IsTrue(bytes.SequenceEqual(Encoding.UTF8.GetBytes(expected ?? "")));
            }));
            Assert.AreEqual(4, seen);
            Check(Read(output.AsSpan(1, 4)));
            CollectionAssert.AreEqual(input, output);
            Assert.AreEqual(before, H5F.get_obj_count(f.Id, H5F.OBJ_ALL));
        }

        /// <summary>Empty spans transfer zero elements without visiting the dummy native slot.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void EmptyStringSpans(bool nullSpace)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = nullSpace ? f.Own(H5S.create(H5S.class_t.NULL), H5S.close) : f.Space(0);
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "words", type, space), H5A.close);

            Assert.ThrowsExactly<ArgumentNullException>(() => H5D.write_utf8_strings(dataset, null));
            Assert.ThrowsExactly<ArgumentNullException>(() => H5A.write_utf8_strings(attribute, null));
            Check(H5D.write_utf8_strings(dataset, ReadOnlySpan<string>.Empty));
            Check(H5A.write_utf8_strings(attribute, ReadOnlySpan<string>.Empty));
            Check(H5D.read_utf8_strings(dataset, Span<string>.Empty));
            Check(H5A.read_utf8_strings(attribute, Span<string>.Empty));
            Check(H5D.read_utf8_strings(dataset, (_, _, _) => Assert.Fail()));
            Check(H5A.read_utf8_strings(attribute, (_, _, _) => Assert.Fail()));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, ""u8));
            Assert.ThrowsExactly<ArgumentException>(() => H5A.write_utf8_string(attribute, ""u8));
        }

        /// <summary>Checks that scalar byte slices are terminated, validated and distinguished from null strings.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ScalarUtf8Bytes(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space();
            long id = attribute ? f.Own(H5A.create(f.Id, "word", type, space), H5A.close) : f.Create(type, space);
            int Write(ReadOnlySpan<byte> bytes) => attribute ? H5A.write_utf8_string(id, bytes) : H5D.write_utf8_string(id, bytes);
            string Read()
            {
                string value;
                Check(attribute ? H5A.read_utf8_string(id, out value) : H5D.read_utf8_string(id, out value));
                return value;
            }

            Check(attribute ? H5A.write_utf8_string(id, null) : H5D.write_utf8_string(id, null));
            Assert.IsNull(Read());
            Check(Write(ReadOnlySpan<byte>.Empty));
            Assert.AreEqual("", Read());
            Check(Write("!東京 🌍!"u8[1..^1]));
            Assert.ThrowsExactly<ArgumentException>(() => Write("a\0b"u8));
            Assert.ThrowsExactly<ArgumentException>(() => Write("a\0"u8));
            Assert.ThrowsExactly<ArgumentException>(() => Write("🌍"u8[..3]));
            Assert.AreEqual("東京 🌍", Read());

            string large = new string('λ', 65537);
            Check(Write(Encoding.UTF8.GetBytes(large)));
            Assert.AreEqual(large, Read());
        }

        /// <summary>Malformed native data never reaches the visitor and cleanup permits a subsequent valid read.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void InvalidUtf8Visitor(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            long space = f.Space();
            long id = attribute ? f.Own(H5A.create(f.Id, "word", type, space), H5A.close) : f.Create(type, space);
            int Visit(Utf8StringVisitor visitor) => attribute ? H5A.read_utf8_strings(id, visitor) : H5D.read_utf8_strings(id, visitor);

            byte* invalid = stackalloc byte[] { 0xff, 0 };
            var buffer = (IntPtr)(&invalid);
            Check(attribute ? H5A.write(id, type, buffer) : H5D.write(id, type, space, H5S.ALL, H5P.DEFAULT, buffer));
            Assert.ThrowsExactly<DecoderFallbackException>(() => Visit((_, _, _) => Assert.Fail()));

            Check(attribute ? H5A.write_utf8_string(id, "ok"u8) : H5D.write_utf8_string(id, "ok"u8));
            Check(Visit((_, bytes, _) => Assert.IsTrue(bytes.SequenceEqual("ok"u8))));
        }
#endif

        /// <summary>Verifies that failed encoding leaves the previous value readable.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void EncodingFailure(bool attribute)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.copy(H5T.C_S1), H5T.close);
            Check(H5T.set_size(type, H5T.VARIABLE));
            Check(H5T.set_cset(type, H5T.cset_t.UTF8));
            long space = f.Space(2);
            long d = f.Create(type, space);
            long a = f.Own(H5A.create(d, "labels", type, space), H5A.close);
            int Write(string[] data) => attribute ? H5A.write_utf8_strings(a, data) : H5D.write_utf8_strings(d, data);
            string[] good = ["ab", "cd"];
            Check(Write(good));
            var before = H5F.get_obj_count(f.Id, H5F.OBJ_ALL);
            Assert.ThrowsExactly<EncoderFallbackException>(() => Write(["ok", "\ud800"]));
            Assert.ThrowsExactly<ArgumentException>(() => Write(["ok", "a\0b"]));
            Assert.ThrowsExactly<ArgumentException>(() => Write(["ok"]));
            string[] result;
            Check(attribute ? H5A.read_utf8_strings(a, out result) : H5D.read_utf8_strings(d, out result));
            CollectionAssert.AreEqual(good, result);
            Assert.AreEqual(before, H5F.get_obj_count(f.Id, H5F.OBJ_ALL));
        }

        /// <summary>Verifies that a numeric object cannot be treated as variable-length text.</summary>
        [TestMethod]
        public void NumericTypeRejected()
        {
            using var f = new TestFile();
            long d = f.Create(H5T.NATIVE_INT, f.Space());
            long a = f.Own(H5A.create(d, "n", H5T.NATIVE_INT, f.Space()), H5A.close);
            int value = 42;
            Check(H5D.write(d, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)(&value)));
            Check(H5A.write(a, H5T.NATIVE_INT, (IntPtr)(&value)));
#if NET8_0_OR_GREATER && !HDF_LEGACY
            Assert.IsTrue(H5D.read_utf8_strings(d, (_, _, _) => Assert.Fail()) < 0);
            Assert.IsTrue(H5A.read_utf8_strings(a, (_, _, _) => Assert.Fail()) < 0);
            Assert.IsTrue(H5D.write_utf8_string(d, "text"u8) < 0);
            Assert.IsTrue(H5A.write_utf8_string(a, "text"u8) < 0);
#endif
            Assert.IsTrue(H5D.read_utf8_strings(d, out _) < 0);
            Assert.IsTrue(H5A.read_utf8_strings(a, out _) < 0);
            Assert.IsTrue(H5D.read_utf8_string(d, out var data) < 0);
            Assert.IsTrue(H5A.read_utf8_string(a, out var label) < 0);
            Assert.IsNull(data);
            Assert.IsNull(label);
            int result = 0;
            Check(H5D.read(d, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)(&result)));
            Assert.AreEqual(value, result);
        }

        /// <summary>Checks the padding HDF5 adds when converting to a wider fixed string.</summary>
        [TestMethod]
        [DataRow(H5T.str_t.NULLPAD)]
        [DataRow(H5T.str_t.NULLTERM)]
        [DataRow(H5T.str_t.SPACEPAD)]
        public void FixedLengthPadding(H5T.str_t padding)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.copy(H5T.C_S1), H5T.close);
            Check(H5T.set_size(type, (IntPtr)8));
            Check(H5T.set_strpad(type, padding));
            Check(H5T.set_cset(type, H5T.cset_t.UTF8));
            long memory = f.Own(H5T.copy(type), H5T.close);
            Check(H5T.set_size(memory, (IntPtr)4));
            Check(H5T.set_strpad(memory, H5T.str_t.NULLTERM));
            var buffer = Encoding.UTF8.GetBytes("水\0");
            fixed (byte* p = buffer)
                Check(H5D.write(f.Create(type, f.Space()), memory, 0, 0, 0, (IntPtr)p));
            f.Reopen();
            long dataset = f.Open();
            type = f.Own(H5D.get_type(dataset), H5T.close);
            Assert.AreEqual(padding, H5T.get_strpad(type));
            Assert.AreEqual(H5T.cset_t.UTF8, H5T.get_cset(type));
            byte[] output = new byte[8];
            fixed (byte* p = output)
                Check(H5D.read(dataset, type, 0, 0, 0, (IntPtr)p));
            Assert.AreEqual("水" + new string(padding == H5T.str_t.SPACEPAD ? ' ' : '\0', 5), Encoding.UTF8.GetString(output));
        }
    }
}
