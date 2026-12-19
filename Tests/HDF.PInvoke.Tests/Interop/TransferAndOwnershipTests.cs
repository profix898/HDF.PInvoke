using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks caller-owned storage, raw chunks and native identifier lifetimes.</summary>
    [TestClass]
    [TestCategory("Interop")]
    public unsafe class TransferAndOwnershipTests
    {
        /// <summary>Exercises the shared direct chunk API and verifies the result via logical dataset I/O.</summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        public void DirectChunks(int row)
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(list, 2, new ulong[] { 1, 4 }));
            long d = f.Create(H5T.NATIVE_INT, f.Space(2, 4), list);
            ulong[] offset = [(ulong)row, 0];
            int[] values = [42, -7, 0, 100000];
            uint mask = 0;
            int[] actual = new int[4];
            fixed (int* source = values, dest = actual)
            {
                Check(H5DO.write_chunk(d, 0, 0, ref offset[0], (IntPtr)16, (IntPtr)source));
                Check(H5DO.read_chunk(d, 0, ref offset[0], ref mask, (IntPtr)dest));
            }
            CollectionAssert.AreEqual(values, actual);
            ulong size = 0;
            Check(H5D.get_chunk_storage_size(d, offset, ref size));
            Assert.AreEqual(16UL, size);
#if !HDF_LEGACY
            ulong address = 0;
            Check(H5D.get_chunk_info_by_coord(d, offset.AsSpan(), ref mask, ref address, ref size));
            Assert.AreEqual(16UL, size);
            Assert.AreEqual(0u, mask);
            values[2] = 123;
            Check(H5D.write_chunk(d, 0, 0, offset.AsSpan(), MemoryMarshal.AsBytes(values.AsSpan())));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_chunk(d, 0, 0, offset.AsSpan(0, 1), new byte[16]));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.get_chunk_info_by_coord(d, offset.AsSpan(0, 1), ref mask, ref address, ref size));
#endif
            f.Reopen();
            var output = new int[8];
            fixed (int* p = output)
                Check(H5D.read(f.Open(), H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            CollectionAssert.AreEqual(values, output.Skip(row * 4).Take(4).ToArray());
            Assert.IsTrue(output.Skip((1 - row) * 4).Take(4).All(x => x == 0));
        }

        /// <summary>Verifies private error class names, message ownership and literal UTF-8 output.</summary>
        [TestMethod]
        [DataRow(H5E.type_t.MAJOR)]
        [DataRow(H5E.type_t.MINOR)]
        public void CustomErrors(H5E.type_t kind)
        {
            using var f = new TestFile();
            long cls = f.Own(H5E.register_class("診断", "Example", "1"), H5E.unregister_class);
            long msg = f.Own(H5E.create_msg(cls, kind, "100% 完了"), H5E.close_msg);
            var name = new StringBuilder(32);
            Assert.AreEqual((IntPtr)6, H5E.get_class_name(cls, name, (IntPtr)32));
            Assert.AreEqual("診断", name.ToString());
            var actual = default(H5E.type_t);
            Assert.AreEqual((IntPtr)11, H5E.get_msg(msg, ref actual, name, (IntPtr)32));
            Assert.AreEqual(kind, actual);
            Assert.AreEqual("100% 完了", name.ToString());
#if !HDF_LEGACY
            Assert.AreEqual("100% 完了", H5E.get_msg(msg, out var messageType));
            Assert.AreEqual(kind, messageType);
#endif
            long stack = f.Own(H5E.create_stack(), H5E.close_stack);
            Check(H5E.print(stack, IntPtr.Zero));
            Check(H5E.push(stack, "file", "test", 42, cls, kind == H5E.type_t.MAJOR ? msg : H5E.NONE_MAJOR,
                kind == H5E.type_t.MINOR ? msg : H5E.NONE_MINOR, "%s 🔍"));
            Assert.AreEqual(1L, H5E.get_num(stack).ToInt64());
        }

        /// <summary>Removing an identifier returns the original caller-owned object without freeing it.</summary>
        [TestMethod]
        public void IdentifierOwnership()
        {
            var type = H5I.register_type2(0, null);
            Assert.IsTrue(H5I.type_exists(type) > 0);
            try
            {
                int references = H5I.inc_type_ref(type);
                Assert.IsTrue(references > 1);
                Assert.AreEqual(references - 1, H5I.dec_type_ref(type));
                int value = 5;
                IntPtr pointer = (IntPtr)(&value);
                long id = H5I.register(type, pointer);
                Assert.AreEqual(1, H5I.get_ref(id));
                Assert.AreEqual(pointer, H5I.object_verify(id, type));
                ulong count = 0;
                Check(H5I.nmembers(type, ref count));
                Assert.AreEqual(1UL, count);
                Assert.AreEqual(pointer, H5I.remove_verify(id, type));
                Check(H5I.nmembers(type, ref count));
                Assert.AreEqual(0UL, count);
                Assert.AreEqual(0, H5I.is_valid(id));
            }
            finally { Check(H5I.destroy_type(type)); }
        }

        /// <summary>Checks that the property list owns a copy and that the caller owns the returned image.</summary>
        [TestMethod]
        public void ImageOwnership()
        {
            using var f = new TestFile();
            long list = f.List(H5P.FILE_ACCESS);
            byte[] source = [1, 3, 5, 7];
#if HDF_LEGACY
            fixed (byte* p = source)
                Check(H5P.set_file_image(list, (IntPtr)p, (IntPtr)source.Length));
#else
            Check(H5P.set_file_image(list, source.AsSpan()));
#endif
            source[0] = 99;
            IntPtr image = default, length = default;
            Check(H5P.get_file_image(list, ref image, ref length));
            try
            {
                Assert.AreEqual((IntPtr)4, length);
                Assert.AreEqual((byte)1, Marshal.ReadByte(image));
            }
            finally { Check(H5.free_memory(image)); }
        }

#if !HDF_LEGACY
        /// <summary>Checks shapes, guarded destinations, scale names and reference strings.</summary>
        [TestMethod]
        public void HighLevelMetadata()
        {
            using var f = new TestFile();
            long d = f.Create(H5T.NATIVE_INT, f.Space(4));
            Check(H5DS.set_scale(d, "时间"));
            Assert.AreEqual("时间", H5DS.get_scale_name(d));
            long a = f.Own(H5A.create(d, "values", H5T.NATIVE_INT, f.Space(2, 2)), H5A.close);
            Check(H5A.write<int>(a, H5T.NATIVE_INT, [1, 2, 3, 4]));
            ulong[] shape = new ulong[2];
            Assert.ThrowsExactly<ArgumentException>(() => H5LT.get_attribute_info(f.Id, "data", "values", shape.AsSpan(0, 1), out _, out _));
            Check(H5LT.get_attribute_info(f.Id, "data", "values", shape.AsSpan(), out var cls, out var size));
            CollectionAssert.AreEqual(new ulong[] { 2, 2 }, shape);
            Assert.AreEqual(H5T.class_t.INTEGER, cls);
            Assert.AreEqual(4UL, size.ToUInt64());
            int[] data = new int[6];
            Assert.ThrowsExactly<ArgumentException>(() => H5LT.get_attribute(f.Id, "data", "values", H5T.NATIVE_INT, data.AsSpan(1, 3)));
            Check(H5LT.get_attribute(f.Id, "data", "values", H5T.NATIVE_INT, data.AsSpan(1, 4)));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 0 }, data);
            Check(H5R.create_attr(f.Id, "data", "values", 0, out var reference));
            try { Assert.AreEqual("values", H5R.get_attr_name(ref reference)); }
            finally { Check(H5R.destroy(ref reference)); }

            long[] objects = [-1, -1];
            Assert.AreEqual((IntPtr)1, H5F.get_obj_ids(f.Id, H5F.OBJ_DATASET, objects.AsSpan(0, 1)));
            Assert.AreEqual(d, objects[0]);
            Assert.AreEqual(-1L, objects[1]);
            Check(H5LT.dtype_to_text(H5T.IEEE_F64BE, Span<byte>.Empty, H5LT.lang_t.DDL, out var required));
            var text = new byte[checked((int)required)];
            Check(H5LT.dtype_to_text(H5T.IEEE_F64BE, text.AsSpan(), H5LT.lang_t.DDL, out _));
            StringAssert.Contains(Encoding.ASCII.GetString(text), "F64BE");
        }

        /// <summary>Checks short and exact pixel buffers for both supported RGB layouts.</summary>
        [TestMethod]
        [DataRow("INTERLACE_PIXEL")]
        [DataRow("INTERLACE_PLANE")]
        public void RgbImages(string layout)
        {
            using var f = new TestFile();
            var input = Enumerable.Range(1, 18).Select(x => (byte)x).ToArray();
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.make_image_24bit(f.Id, "image", 3, 2, layout, input.AsSpan(0, 17)));
            Check(H5IM.make_image_24bit(f.Id, "image", 3, 2, layout, input.AsSpan()));
            var actual = new byte[18];
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.read_image(f.Id, "image", actual.AsSpan(0, 17)));
            Check(H5IM.read_image(f.Id, "image", actual.AsSpan()));
            CollectionAssert.AreEqual(input, actual);
        }

        /// <summary>Checks filter parameters, packet cursor advancement and soft-link names.</summary>
        [TestMethod]
        public void SpanOutputs()
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_filter(list, H5Z.filter_t.DEFLATE, 0, [2u]));
            Check(H5P.modify_filter(list, H5Z.filter_t.DEFLATE, 0, [5u]));
            uint flags = 0, config = 0;
            IntPtr count = (IntPtr)1;
            var parameters = new uint[1];
            Check(H5P.get_filter_by_id(list, H5Z.filter_t.DEFLATE, ref flags, ref count, parameters, IntPtr.Zero, null, ref config));
            Assert.AreEqual(5u, parameters[0]);

            long table = f.Own(H5PT.create(f.Id, "packets", H5T.NATIVE_INT, 4, 0), H5PT.close);
            Check(H5PT.append<int>(table, [2, 4, 6]));
            Check(H5PT.create_index(table));
            int[] values = new int[2];
            Check(H5PT.get_next(table, values.AsSpan()));
            CollectionAssert.AreEqual(new[] { 2, 4 }, values);
            Check(H5PT.get_index(table, out var cursor));
            Assert.AreEqual(2UL, cursor);
            Check(H5L.create_soft("/packets", f.Id, "ref"));
            byte[] link = new byte[9];
            Check(H5L.get_val(f.Id, "ref", link.AsSpan()));
            Assert.AreEqual("/packets\0", Encoding.ASCII.GetString(link));
        }
#endif
    }
}
