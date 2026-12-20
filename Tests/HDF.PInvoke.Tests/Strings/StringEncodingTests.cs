using System;
using System.Collections.Generic;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks stored character sets, exact name conversion and the reasons reported for rejected calls.</summary>
    [TestClass]
    [TestCategory("Strings")]
    public unsafe class StringEncodingTests
    {
        /// <summary>Returns the messages currently on the default error stack.</summary>
        private static string Errors(string expectedFunction = null)
        {
            var messages = new List<string>();
            Check(H5E.walk(H5E.DEFAULT, H5E.direction_t.H5E_WALK_UPWARD, (uint _, ref H5E.error_t error, IntPtr _1) =>
            {
                if (expectedFunction != null)
                {
                    Assert.AreEqual(expectedFunction, error.func_name);
                }

                messages.Add(error.desc);
                return 0;
            }, IntPtr.Zero));

            return string.Join("; ", messages);
        }

        /// <summary>Creates the ASCII variable-length type that C and Fortran applications commonly store.</summary>
        private static long AsciiType(TestFile f)
        {
            long type = f.Own(H5T.create_variable_utf8_string(), H5T.close);
            Check(H5T.set_cset(type, H5T.cset_t.ASCII));
            return type;
        }

        /// <summary>The helpers match the stored character set because HDF5 does not convert between them.</summary>
        [TestMethod]
        public void AsciiStringsRoundTrip()
        {
            using var f = new TestFile();
            long type = AsciiType(f), space = f.Space(3);
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "label", type, space), H5A.close);
            var expected = new[] { "plain", "", null };

            Check(H5D.write_utf8_strings(dataset, expected));
            Check(H5A.write_utf8_strings(attribute, expected));
            Check(H5D.read_utf8_strings(dataset, out var data));
            Check(H5A.read_utf8_strings(attribute, out var labels));
            CollectionAssert.AreEqual(expected, data);
            CollectionAssert.AreEqual(expected, labels);
        }

        /// <summary>Text outside ASCII must not be stored under an ASCII label, and must leave existing data alone.</summary>
        [TestMethod]
        public void AsciiObjectsRejectOtherCharacters()
        {
            using var f = new TestFile();
            long type = AsciiType(f), space = f.Space();
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "label", type, space), H5A.close);
            Check(H5D.write_utf8_string(dataset, "old"));
            Check(H5A.write_utf8_string(attribute, "old"));

            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, "°C"));
            Assert.ThrowsExactly<ArgumentException>(() => H5A.write_utf8_string(attribute, "°C"));
#if NET8_0_OR_GREATER && !HDF_LEGACY
            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, "°C"u8));
            Check(H5A.write_utf8_string(attribute, "old"u8));
#endif
            Check(H5D.read_utf8_string(dataset, out var data));
            Check(H5A.read_utf8_string(attribute, out var label));
            Assert.AreEqual("old", data);
            Assert.AreEqual("old", label);
        }

        /// <summary>A fixed-width ASCII file type must never be used directly as a pointer table.</summary>
        [TestMethod]
        public void FixedAsciiObjectsRejectNonAsciiBeforeConversion()
        {
            using var f = new TestFile();
            long type = f.Own(H5T.copy(H5T.C_S1), H5T.close);
            Check(H5T.set_size(type, (IntPtr)32));
            long dataset = f.Create(type, f.Space());

            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_utf8_string(dataset, "東京"));
        }

        /// <summary>An altered name could address a different object, so both short and long names must convert exactly.</summary>
        [TestMethod]
        [DataRow(1)]
        [DataRow(600)]
        public void NamesMustConvertExactly(int length)
        {
            using var f = new TestFile();
            string name = new string('a', length);
            f.Own(H5G.create(f.Id, name), H5G.close);

            Assert.ThrowsExactly<ArgumentException>(() => H5L.exists(f.Id, name + "\0b"));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.open(f.Id, name + "\0b"));
            Assert.ThrowsExactly<ArgumentException>(() => H5L.delete(f.Id, name + "\0b"));
            Assert.ThrowsExactly<EncoderFallbackException>(() => H5G.create(f.Id, name + "\ud800"));
            Assert.ThrowsExactly<EncoderFallbackException>(() => H5D.open(f.Id, name + "\ud800"));
            Assert.AreEqual(1, H5L.exists(f.Id, name));
            f.Own(H5G.create(f.Id, name + "東京🌍"), H5G.close);
            Assert.AreEqual(1, H5L.exists(f.Id, name + "東京🌍"));
        }

        /// <summary>Retained registration strings obey the same rules as names marshalled for a single call.</summary>
        [TestMethod]
        public void RegistrationTextMustConvertExactly()
        {
            var filter = new H5Z.class_t { version = H5Z.CLASS_T_VERS, name = "wrong\0name" };
            var link = new H5L.class_t { version = H5L.LINK_CLASS_T_VERS, comment = "bad\ud800" };

            Assert.ThrowsExactly<ArgumentException>(() => H5Z.register(ref filter));
            Assert.ThrowsExactly<EncoderFallbackException>(() => H5L.register(ref link));
        }

        /// <summary>Error text stays lenient so that reporting a failure cannot fail itself.</summary>
        [TestMethod]
        public void ErrorMessagesAcceptMalformedText()
        {
            Check(H5E.clear(H5E.DEFAULT));
            Check(H5E.push(H5E.DEFAULT, "file", "function", 1, H5E.ERR_CLS, H5E.ARGS, H5E.BADVALUE, "bad \ud800"));
            Assert.AreEqual("bad \ufffd", Errors());
            Check(H5E.clear(H5E.DEFAULT));
        }

        /// <summary>Nested byte-array queries must not overwrite the outer iterator's borrowed UTF-8 name.</summary>
        [TestMethod]
        public void NestedAttributeNameQueries()
        {
            using var f = new TestFile();
            long dataset = f.Create(H5T.NATIVE_INT, f.Space(), name: "東京");
            long attribute = f.Own(H5A.create(dataset, "測定", H5T.NATIVE_INT, f.Space()), H5A.close);
            byte[] path = Encoding.UTF8.GetBytes("東京\0");
            ulong index = 0;
            int calls = 0;

            int Visit(long location, IntPtr name, ref H5A.info_t info, IntPtr data)
            {
                calls++;
                var original = Encoding.UTF8.GetString((byte*)name, 6);
                Assert.AreEqual("測定", original);
                Assert.AreEqual((IntPtr)6, H5A.get_name(attribute, (IntPtr)32, (byte[])null));
                Assert.AreEqual((IntPtr)6, H5A.get_name_by_idx(f.Id, path, H5.index_t.NAME,
                    H5.iter_order_t.NATIVE, 0, null, (IntPtr)32));
                byte[] buffer = [1, 1, 1, 1, 77];
                Assert.AreEqual((IntPtr)6, H5A.get_name_by_idx(f.Id, path, H5.index_t.NAME,
                    H5.iter_order_t.NATIVE, 0, buffer, (IntPtr)4));
                CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("測\0M"), buffer);
                Assert.AreEqual(original, Encoding.UTF8.GetString((byte*)name, 6));
                return 0;
            }

            Check(H5A.iterate_by_name(f.Id, path, H5.index_t.NAME, H5.iter_order_t.NATIVE, ref index, Visit, IntPtr.Zero));
            Assert.AreEqual(1, calls);
        }

        /// <summary>Metadata log paths report the full UTF-8 byte count even when only a prefix fits.</summary>
        [TestMethod]
        public void LogPathRespectsByteCapacity()
        {
            using var f = new TestFile();
            long list = f.Own(H5P.create(H5P.FILE_ACCESS), H5P.close);
            const string path = "東京.log";
            Check(H5P.set_mdc_log_options(list, 1, path, 0));

            byte enabled = 0, start = 1;
            var text = new StringBuilder("stale", 64);
            var size = (IntPtr)3;
            Check(H5P.get_mdc_log_options(list, ref enabled, text, ref size, ref start));
            Assert.AreEqual("東", text.ToString());
            Assert.AreEqual((IntPtr)(Encoding.UTF8.GetByteCount(path) + 1), size);
            Assert.AreEqual((byte)1, enabled);
            Assert.AreEqual((byte)0, start);

            Check(H5P.get_mdc_log_options(list, ref enabled, text, ref size, ref start));
            Assert.AreEqual(path, text.ToString());
        }

        /// <summary>Closing the helper's temporary identifiers must not discard the native reason for a failure.</summary>
        [TestMethod]
        public void StringFailuresKeepNativeErrors()
        {
            using var f = new TestFile();
            long dataset = f.Create(H5T.NATIVE_INT, f.Space());

            Assert.IsTrue(H5D.read_utf8_string(dataset, out _) < 0);
            StringAssert.Contains(Errors(), "unable to convert between src and dest datatype");
        }

        /// <summary>Calls rejected by the wrapper explain themselves on the HDF5 error stack.</summary>
        [TestMethod]
        public void RejectedCallsExplainTheReason()
        {
            using var f = new TestFile();
            long dataset = f.Create(H5T.NATIVE_INT, f.Space());
            uint filters = 0;

            Assert.IsTrue(H5D.read_chunk(dataset, H5P.DEFAULT, new ulong[] { 0 }, ref filters, IntPtr.Zero) < 0);
            StringAssert.Contains(Errors(), "has no chunks");
            Assert.IsTrue(H5IM.get_palette(f.Id, "missing", -1, (IntPtr)(&filters)) < 0);
            StringAssert.Contains(Errors(), "index is negative");
#if NET8_0_OR_GREATER && !HDF_LEGACY
            Assert.IsTrue(H5D.read(dataset, H5T.NATIVE_INT, H5S.PLIST, H5S.ALL, H5P.DEFAULT, new int[1]) < 0);
            StringAssert.Contains(Errors("Dataset"), "H5S.PLIST");
#endif
        }
    }
}
