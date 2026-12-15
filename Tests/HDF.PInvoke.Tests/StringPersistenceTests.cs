using System;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks string ownership and encoding across dataset and attribute transfers.</summary>
    [TestClass]
    public unsafe class StringPersistenceTests
    {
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
            Assert.IsTrue(H5D.read_utf8_strings(d, out _) < 0);
            Assert.IsTrue(H5A.read_utf8_strings(a, out _) < 0);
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
