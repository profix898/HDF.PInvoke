#if !HDF_LEGACY
using System;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Verifies failure contracts specific to managed, capacity-checked span overloads.</summary>
    [TestClass]
    [TestCategory("Spans")]
    public class SpanFailureTests
    {
        /// <summary>Checks sparse offsets against the last addressed element in inherited and explicit memory spaces.</summary>
        [TestMethod]
        public void SparseOffsetBoundsAndRecovery()
        {
            using var f = new TestFile();
            long space = f.Space(3, 4);
            long dataset = f.Create(H5T.NATIVE_INT, space);
            int[] source = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
            Check(H5D.write<int>(dataset, H5T.NATIVE_INT, 0, 0, 0, source));

            Check(H5S.select_elements(space, H5S.seloper_t.SET, (IntPtr)2, [0UL, 0, 1, 2]));
            var output = new int[14];
            int Read(long memory, int length) =>
                H5D.read(dataset, H5T.NATIVE_INT, memory, space, 0, output.AsSpan(1, length));

            Check(H5S.offset_simple(space, new long[] { 2, 1 }));
            Assert.IsTrue(Read(H5S.ALL, 12) < 0);
            Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
            CollectionAssert.AreEqual(new int[14], output);

            Check(H5S.offset_simple(space, new long[] { 1, 1 }));
            Assert.ThrowsExactly<ArgumentException>(() => Read(H5S.ALL, 11));
            Check(Read(H5S.ALL, 12));
            CollectionAssert.AreEqual(new int[] { 0, 0, 0, 0, 0, 0, 6, 0, 0, 0, 0, 0, 12, 0 }, output);

            long memory = f.Space(2, 3);
            Check(H5S.select_elements(memory, H5S.seloper_t.SET, (IntPtr)2, [1UL, 1, 0, 0]));
            Array.Clear(output);
            Assert.ThrowsExactly<ArgumentException>(() => Read(memory, 4));
            Check(Read(memory, 5));
            CollectionAssert.AreEqual(new int[] { 0, 12, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0, 0 }, output);
        }

        /// <summary>Failed rank queries must return errors without writing any output coordinates.</summary>
        [TestMethod]
        public void InvalidRank()
        {
            ulong[] shape = [31, 41];
            var output = shape.AsSpan();
            Assert.IsTrue(H5S.get_simple_extent_dims(-1, output) < 0);
            Assert.IsTrue(H5S.H5Sget_regular_hyperslab(-1, output, default, default, default) < 0);
            Assert.IsTrue(H5S.get_select_bounds(-1, output, output) < 0);
            Assert.IsTrue(H5S.get_select_elem_pointlist(-1, 0, 1, output) < 0);
            Assert.IsTrue(H5S.get_select_hyper_blocklist(-1, 0, 1, output) < 0);
            Assert.IsTrue(H5S.select_hyperslab(-1, H5S.seloper_t.SET, output, default, output) < 0);
            Assert.IsTrue(H5S.select_elements(-1, H5S.seloper_t.SET, (IntPtr)1, output) < 0);
            Assert.IsTrue(H5S.offset_simple(-1, ReadOnlySpan<long>.Empty) < 0);
            Assert.IsTrue(H5T.get_array_dims(-1, output) < 0);
            Assert.IsTrue(H5D.set_extent(-1, output) < 0);
            Assert.IsTrue(H5LD.get_dset_dims(-1, output) < 0);
            Assert.IsTrue(H5LD.get_dset_elmts(-1, output, output, null, output) < 0);
            CollectionAssert.AreEqual(new ulong[] { 31, 41 }, shape);
        }

        /// <summary>Closing a temporary space must leave the failed datatype query visible to the caller.</summary>
        [TestMethod]
        public void InvalidMemoryTypeKeepsErrorUntilNextTransfer()
        {
            using var f = new TestFile();
            long scalar = f.Space();
            long type = H5T.NATIVE_INT;
            long dataset = f.Create(type, scalar);
            long attribute = f.Own(H5A.create(dataset, "value", type, scalar), H5A.close);
            int[] values = [42];
            Check(H5D.write<int>(dataset, type, 0, 0, 0, values));
            Check(H5A.write<int>(attribute, type, values));

            foreach (bool isAttribute in new[] { false, true })
            {
                int Read(long memoryType) => isAttribute
                    ? H5A.read(attribute, memoryType, values.AsSpan())
                    : H5D.read(dataset, memoryType, 0, 0, 0, values.AsSpan());

                values[0] = 17;
                Assert.IsTrue(Read(-1) < 0);
                Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
                Assert.AreEqual(17, values[0]);

                Check(Read(type));
                Assert.AreEqual(0L, H5E.get_num(H5E.DEFAULT).ToInt64());
                Assert.AreEqual(42, values[0]);
            }
        }

        /// <summary>Invalid metadata or inaccessible objects must not overwrite the caller's data.</summary>
        [TestMethod]
        public void FailedTransfersPreserveDestination()
        {
            using var f = new TestFile();
            long scalar = f.Space();
            long dataset = f.Create(H5T.NATIVE_INT, scalar);
            int[] values = [42];
            var output = values.AsSpan();
            Assert.IsTrue(H5D.read(-1, H5T.NATIVE_INT, 0, 0, 0, output) < 0);
            Assert.IsTrue(H5D.read(dataset, -1, 0, 0, 0, output) < 0);
            Assert.IsTrue(H5D.read(dataset, H5T.NATIVE_INT, -1, 0, 0, output) < 0);
            Assert.IsTrue(H5D.read(dataset, H5T.NATIVE_INT, H5S.BLOCK, -1, 0, output) < 0);
            Assert.IsTrue(H5D.write<int>(-1, H5T.NATIVE_INT, 0, 0, 0, output) < 0);
            Assert.IsTrue(H5A.read(-1, H5T.NATIVE_INT, output) < 0);
            Assert.IsTrue(H5A.write<int>(-1, H5T.NATIVE_INT, output) < 0);
            Assert.IsTrue(H5D.fill(7, -1, output, H5T.NATIVE_INT, scalar) < 0);
            Assert.IsTrue(H5D.fill(7, H5T.NATIVE_INT, output, H5T.NATIVE_INT, -1) < 0);
            Assert.IsTrue(H5D.fill(output, H5T.NATIVE_INT, -1) < 0);
            Assert.IsTrue(H5D.fill(output, -1, scalar) < 0);
            Assert.IsTrue(H5LT.read_dataset(f.Id, "absent", H5T.NATIVE_INT, output) < 0);
            Assert.IsTrue(H5LT.get_attribute(f.Id, "data", "absent", H5T.NATIVE_INT, output) < 0);
            Assert.IsTrue(H5LT.make_dataset<int>(f.Id, "bad", [1], -1, output) < 0);
            Assert.AreEqual(0, H5L.exists(f.Id, "bad"));
            Assert.IsTrue(H5LT.get_dataset_info(f.Id, "absent", Span<ulong>.Empty, out _, out _) < 0);
            Assert.IsTrue(H5LT.get_attribute_info(f.Id, "data", "absent", Span<ulong>.Empty, out _, out _) < 0);
            Assert.AreEqual(42, values[0]);
        }

        /// <summary>Bad datatypes are reported before the scalar or packed buffer is pinned.</summary>
        [TestMethod]
        public void InvalidType()
        {
            Assert.IsTrue(H5T.enum_insert(-1, "name", 1) < 0);
            Assert.IsTrue(H5T.enum_valueof<int>(-1, "name", out int value) < 0);
            Assert.AreEqual(0, value);
            Assert.IsTrue(H5T.enum_nameof(-1, 1, Span<byte>.Empty) < 0);
            Assert.IsTrue(H5T.convert(-1, H5T.NATIVE_INT, (IntPtr)1, new byte[4]) < 0);
            Assert.IsTrue(H5T.convert(H5T.NATIVE_INT, -1, (IntPtr)1, new byte[4]) < 0);
            Assert.IsTrue(H5P.set_fill_value(-1, -1, 5) < 0);
            Assert.IsTrue(H5P.get_fill_value<int>(-1, -1, out int fill) < 0);
            Assert.AreEqual(0, fill);
        }

        /// <summary>Checks an invalid shifted selection followed by successful reuse of the same dataspace.</summary>
        [TestMethod]
        public void SelectionOffset()
        {
            using var f = new TestFile();
            long space = f.Space(4);
            Check(H5S.select_elements(space, H5S.seloper_t.SET, (IntPtr)1, [2UL]));
            Check(H5S.offset_simple(space, [2L]));
            int[] buffer = [1, 2, 3, 4];
            Assert.IsTrue(H5D.fill(buffer.AsSpan(), H5T.NATIVE_INT, space) < 0);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, buffer);
            Check(H5S.offset_simple(space, [1L]));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.fill(buffer.AsSpan(0, 3), H5T.NATIVE_INT, space));
            Check(H5D.fill(buffer.AsSpan(), H5T.NATIVE_INT, space));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 0 }, buffer);
        }

        /// <summary>Propagates the original exception after unmanaged iteration unwinds and permits a retry.</summary>
        [TestMethod]
        public void IterationFailureAndEarlyStop()
        {
            using var f = new TestFile();
            long space = f.Space(3);
            int[] buffer = [7, 9, 11];
            var failure = new InvalidOperationException("iteration failed");
            H5D.span_operator_t<int> callback = (ref int value, long type, ReadOnlySpan<ulong> point) =>
                point[0] == 1 ? throw failure : 0;

            Assert.IsTrue(H5D.iterate(buffer.AsSpan(), -1, space, callback) < 0);
            Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
            Assert.ThrowsExactly<ArgumentException>(() => H5D.iterate(buffer.AsSpan(), H5T.NATIVE_DOUBLE, space, callback));
            Assert.IsTrue(H5D.iterate(buffer.AsSpan(), H5T.NATIVE_INT, -1, callback) < 0);
            var actual = Assert.ThrowsExactly<InvalidOperationException>(() => H5D.iterate(buffer.AsSpan(), H5T.NATIVE_INT, space, callback));
            Assert.AreSame(failure, actual);
            int seen = 0;
            Assert.AreEqual(5, H5D.iterate(buffer.AsSpan(), H5T.NATIVE_INT, space,
                (ref int value, long type, ReadOnlySpan<ulong> point) => ++seen == 2 ? 5 : 0));
            Assert.AreEqual(2, seen);
        }

        /// <summary>Verifies that preflight failures leave both axes unchanged before a valid append.</summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        public void AppendCapacity(int axis)
        {
            using var f = new TestFile();
            long space = f.Own(H5S.create_simple([2, 3], [H5S.UNLIMITED, H5S.UNLIMITED]), H5S.close);
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(list, [2, 3]));
            long dataset = f.Create(H5T.NATIVE_INT, space, list);
            int[] values = new int[axis == 0 ? 6 : 4];
            int Append(long id, uint dimension, long type, int count) =>
                H5DO.append<int>(id, 0, dimension, (IntPtr)2, type, values.AsSpan(0, count));

            Assert.IsTrue(Append(-1, 0, H5T.NATIVE_INT, 0) < 0);
            Assert.IsTrue(Append(dataset, 2, H5T.NATIVE_INT, 0) < 0);
            Assert.IsTrue(Append(dataset, (uint)axis, -1, 0) < 0);
            Assert.ThrowsExactly<ArgumentException>(() => Append(dataset, (uint)axis, H5T.NATIVE_INT, values.Length - 1));
            ulong[] dimensions = new ulong[2];
            Check(H5LD.get_dset_dims(dataset, dimensions.AsSpan()));
            CollectionAssert.AreEqual(new ulong[] { 2, 3 }, dimensions);

            Check(Append(dataset, (uint)axis, H5T.NATIVE_INT, values.Length));
            Check(H5LD.get_dset_dims(dataset, dimensions.AsSpan()));
            CollectionAssert.AreEqual(axis == 0 ? new ulong[] { 4, 3 } : new ulong[] { 2, 5 }, dimensions);
            Assert.ThrowsExactly<ArgumentException>(() =>
                H5LD.get_dset_elmts(dataset, [2, 3], dimensions, null, values.AsSpan(1)));
            Assert.ThrowsExactly<ArgumentException>(() =>
                H5LD.get_dset_elmts(dataset, [2, 3, 1], dimensions, null, values.AsSpan()));
            Assert.IsTrue(H5LD.get_dset_elmts(dataset, [2, 3], dimensions, "absent", values.AsSpan()) < 0);
        }

        /// <summary>Checks invalid chunk identifiers, missing coordinates and unchanged output masks.</summary>
        [TestMethod]
        public void InvalidChunk()
        {
            using var f = new TestFile();
            long dataset = f.Create(H5T.NATIVE_INT, f.Space());
            byte[] data = [1, 2, 3];
            uint mask = 77;
            ulong address = 31, size = 41;
            Assert.ThrowsExactly<ArgumentException>(() => H5D.read_chunk(dataset, 0, [], ref mask, data.AsSpan()));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_chunk(dataset, 0, 0, ReadOnlySpan<ulong>.Empty, data.AsSpan()));
            Assert.IsTrue(H5D.read_chunk(-1, 0, [0], ref mask, data.AsSpan()) < 0);
            Assert.IsTrue(H5D.write_chunk(-1, 0, 0, [0], data.AsSpan()) < 0);
            Assert.IsTrue(H5D.get_chunk_info(-1, 0, 0, Span<ulong>.Empty, ref mask, ref address, ref size) < 0);
            Assert.IsTrue(H5D.get_chunk_info_by_coord(-1, ReadOnlySpan<ulong>.Empty, ref mask, ref address, ref size) < 0);
            Assert.IsTrue(H5D.get_chunk_storage_size(-1, ReadOnlySpan<ulong>.Empty, ref size) < 0);
            Assert.AreEqual(77u, mask);
            Assert.AreEqual(31UL, address);
            Assert.AreEqual(41UL, size);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, data);
        }

        /// <summary>Rejects short image buffers, malformed palette shapes and unsafe image flags.</summary>
        [TestMethod]
        public void ImageCapacity()
        {
            using var f = new TestFile();
            var bytes = new byte[8];
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.make_image_8bit(f.Id, "img", 3, 3, bytes.AsSpan()));
            Assert.ThrowsExactly<OverflowException>(() => H5IM.make_image_24bit(f.Id, "img", ulong.MaxValue, 2, "INTERLACE_PIXEL", bytes.AsSpan()));
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.make_palette(f.Id, "palette", [1], bytes.AsSpan()));
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.make_palette(f.Id, "palette", [3, 3], bytes.AsSpan()));
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.get_palette_info(f.Id, "img", 0, new ulong[1].AsSpan()));
            Assert.ThrowsExactly<ArgumentException>(() => H5LT.open_file_image(bytes.AsSpan(), H5LT.FILE_IMAGE_DONT_COPY));
            Assert.IsTrue(H5IM.read_image(f.Id, "missing", bytes.AsSpan()) < 0);
            Assert.AreEqual(0, H5L.exists(f.Id, "img"));
            Assert.AreEqual(0, H5L.exists(f.Id, "palette"));
        }

        /// <summary>Rejects nested variable-length records despite a matching managed byte width.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void NestedVariablePackets(bool compound)
        {
            using var f = new TestFile();
            long text = f.Own(H5T.copy(H5T.C_S1), H5T.close);
            Check(H5T.set_size(text, H5T.VARIABLE));
            long record = compound
                ? f.Own(H5T.create(H5T.class_t.COMPOUND, (IntPtr)IntPtr.Size), H5T.close)
                : f.Own(H5T.array_create(text, 1, new ulong[] { 1 }), H5T.close);
            if (compound) Check(H5T.insert(record, "name", IntPtr.Zero, text));
            long table = f.Own(H5PT.create(f.Id, "records", record, 4, 0), H5PT.close);
            var destination = new IntPtr[1];
            Assert.ThrowsExactly<ArgumentException>(() => H5PT.append<IntPtr>(table, destination));
            Assert.ThrowsExactly<ArgumentException>(() => H5PT.get_next(table, destination.AsSpan()));
            Assert.ThrowsExactly<ArgumentException>(() => H5PT.read_packets(table, 0, destination.AsSpan()));
            Check(H5PT.get_num_packets(table, out var count));
            Assert.AreEqual(0UL, count);
        }
        /// <summary>Rejects missing palettes and short destinations without writing into adjacent storage.</summary>
        [TestMethod]
        public void PaletteBufferBoundaries()
        {
            using var f = new TestFile();
            byte[] colors = [1, 2, 3, 4, 5, 6];
            byte[] output = new byte[8];
            Array.Fill(output, (byte)99);
            Assert.IsTrue(H5IM.get_palette(f.Id, "img", 0, output.AsSpan()) < 0);
            Check(H5IM.make_image_8bit(f.Id, "img", 2, 1, new byte[] { 0, 1 }.AsSpan()));
            Assert.IsTrue(H5IM.get_palette(f.Id, "img", 0, output.AsSpan()) < 0);
            Check(H5IM.make_palette(f.Id, "colors", [2, 3], colors.AsSpan()));
            Check(H5IM.link_palette(f.Id, "img", "colors"));

            Assert.IsTrue(H5IM.get_palette(f.Id, "img", 0, IntPtr.Zero) < 0);
            Assert.IsTrue(H5IM.get_palette_info(f.Id, "img", 0, IntPtr.Zero) < 0);
            Assert.ThrowsExactly<ArgumentException>(() => H5IM.get_palette(f.Id, "img", 0, output.AsSpan(1, 5)));
            CollectionAssert.AreEqual(new byte[] { 99, 99, 99, 99, 99, 99, 99, 99 }, output);
            Check(H5IM.get_palette(f.Id, "img", 0, output.AsSpan(1, 6)));
            CollectionAssert.AreEqual(new byte[] { 99, 1, 2, 3, 4, 5, 6, 99 }, output);
        }
    }
}
#endif
