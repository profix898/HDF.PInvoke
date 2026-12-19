using System;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks optional outputs, rank errors and length validation before native dispatch.</summary>
    [TestClass]
    [TestCategory("Interop")]
    public class ManagedBoundaryTests
    {
        /// <summary>Invalid SZIP block sizes must leave existing filters usable.</summary>
        [TestMethod]
        public void InvalidSzipBlockLeavesPipelineUnchanged()
        {
            using var f = new TestFile();
            long properties = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_shuffle(properties));
            Assert.IsTrue(H5P.set_szip(properties, H5Z.SZIP_NN_OPTION_MASK, 7) < 0);
            Assert.AreEqual(1, H5P.get_nfilters(properties));
            Check(H5P.set_deflate(properties, 4));
            Assert.AreEqual(2, H5P.get_nfilters(properties));
        }

        /// <summary>Both SZIP modes compress chunked data and decode it after the file is reopened.</summary>
        [TestMethod]
        [DataRow(H5Z.SZIP_EC_OPTION_MASK)]
        [DataRow(H5Z.SZIP_NN_OPTION_MASK)]
        public unsafe void SzipRoundTrip(uint mode)
        {
            Assert.IsTrue(H5Z.filter_avail(H5Z.filter_t.SZIP) > 0);
            uint flags = 0;
            Check(H5Z.get_filter_info(H5Z.filter_t.SZIP, ref flags));
            const uint required = H5Z.CONFIG_ENCODE_ENABLED | H5Z.CONFIG_DECODE_ENABLED;
            Assert.AreEqual(required, flags & required);

            using var f = new TestFile();
            long properties = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(properties, 1, new ulong[] { 256 }));
            Check(H5P.set_szip(properties, mode, 8));

            var values = new int[1024];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = i / 32;
            }

            long dataset = f.Create(H5T.NATIVE_INT, f.Space((ulong)values.Length), properties);
            fixed (int* p = values)
            {
                Check(H5D.write(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            }

            f.Reopen();
            dataset = f.Open();

            // HDF5 can silently skip an optional filter when writing a chunk.
            ulong stored = H5D.get_storage_size(dataset);
            Assert.IsTrue(stored > 0 && stored < (ulong)values.Length * sizeof(int));

            var actual = new int[values.Length];
            fixed (int* p = actual)
            {
                Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            }

            CollectionAssert.AreEqual(values, actual);
        }

        /// <summary>Each parallel multi-I/O array is mandatory even when another argument is empty.</summary>
        [TestMethod]
        [DataRow(0, "datasets")]
        [DataRow(1, "memoryTypes")]
        [DataRow(2, "memorySpaces")]
        [DataRow(3, "fileSpaces")]
        [DataRow(4, "buffers")]
        public void NullMultiArgument(int index, string parameter)
        {
            long[] Input(int i) => i == index ? null : new long[1];
            IntPtr[] buffers = index == 4 ? null : new IntPtr[1];
            var read = Assert.ThrowsExactly<ArgumentNullException>(() =>
                H5D.read_multi(Input(0), Input(1), Input(2), Input(3), 0, buffers));
            var write = Assert.ThrowsExactly<ArgumentNullException>(() =>
                H5D.write_multi(Input(0), Input(1), Input(2), Input(3), 0, buffers));
            Assert.AreEqual(parameter, read.ParamName);
            Assert.AreEqual(parameter, write.ParamName);
        }

        /// <summary>Rejects empty input and unequal lengths independently of span overload resolution.</summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        public void EmptyMultiArgument(int index)
        {
            long[] Input(int i) => new long[i == index ? 0 : 1];
            var pointers = new IntPtr[index == 4 ? 0 : 1];
            Assert.ThrowsExactly<ArgumentException>(() => H5D.read_multi(Input(0), Input(1), Input(2), Input(3), 0, pointers));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_multi(Input(0), Input(1), Input(2), Input(3), 0, pointers));
        }

        /// <summary>All counts are checked against the actual arrays before querying a native property.</summary>
        [TestMethod]
        [DataRow(-1)]
        [DataRow(2)]
        public void InvalidPropertyCapacity(int length)
        {
            IntPtr size = (IntPtr)length;
            var bytes = new byte[] { 123 };
            IntPtr offset = default;
            ulong extent = 0;
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_external(-1, 0, size, bytes, ref offset, ref extent));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_elink_prefix(-1, bytes, size));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_efile_prefix(-1, bytes, size));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_virtual_dsetname(-1, IntPtr.Zero, bytes, size));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5S.encode(-1, bytes, ref size));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.set_chunk(-1, length, new ulong[1]));
            Assert.ThrowsExactly<ArgumentException>(() => H5P.modify_filter(-1, H5Z.filter_t.DEFLATE, 0, size, new uint[1]));
            Assert.AreEqual((byte)123, bytes[0]);
        }

        /// <summary>Checks the nullable and zero-length branches of the original array signatures.</summary>
        [TestMethod]
        public void OptionalArrays()
        {
            using var f = new TestFile();
            long space = f.Space(6, 8);
            ulong[] shape = [6, 8];
            ulong[] empty = [];
            Assert.ThrowsExactly<ArgumentException>(() => H5S.create_simple(2, shape, new ulong[1]));
            Assert.ThrowsExactly<ArgumentException>(() => H5S.set_extent_simple(space, 2, new ulong[1], shape));
            Assert.ThrowsExactly<ArgumentNullException>(() => H5P.set_chunk(-1, 1, (ulong[])null));
            Assert.ThrowsExactly<ArgumentException>(() => H5P.get_chunk(-1, 2, new ulong[1]));
            Assert.ThrowsExactly<ArgumentNullException>(() => H5P.set_append_flush(-1, 1, null, null, default));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.set_append_flush(-1, 2, new ulong[1], null, default));

            // Bind the array signatures explicitly so both targets execute the same checks.
            var extent = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_simple_extent_dims));
            var regular = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], ulong[], ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_regular_hyperslab));
            var select = LegacyRegressionTests.ArrayMethod<Func<long, H5S.seloper_t, ulong[], ulong[], ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.select_hyperslab));
            var offset = LegacyRegressionTests.ArrayMethod<Func<long, long[], int>>(typeof(H5S), nameof(H5S.offset_simple));

            Assert.AreEqual(2, extent(space, empty, empty));
            var maximum = new ulong[2];
            Assert.AreEqual(2, extent(space, empty, maximum));
            CollectionAssert.AreEqual(shape, maximum);
            Check(select(space, H5S.seloper_t.SET, [1, 2], empty, [2, 3], empty));
            Check(offset(space, [1, 0]));
            Check(offset(space, []));
            Check(offset(space, null));
            Check(regular(space, empty, empty, empty, empty));
            ulong[] start = new ulong[2], stride = new ulong[2], count = new ulong[2], block = new ulong[2];
            Check(select(space, H5S.seloper_t.SET, [0, 1], [3, 4], [2, 2], [2, 2]));
            Check(regular(space, start, stride, count, block));
            CollectionAssert.AreEqual(new ulong[] { 0, 1 }, start);
            CollectionAssert.AreEqual(new ulong[] { 3, 4 }, stride);
            CollectionAssert.AreEqual(new ulong[] { 2, 2 }, count);
            CollectionAssert.AreEqual(new ulong[] { 2, 2 }, block);
            Assert.ThrowsExactly<ArgumentException>(() => select(space, H5S.seloper_t.SET, null, null, shape, null));
            Assert.ThrowsExactly<ArgumentException>(() => select(space, H5S.seloper_t.SET, shape, null, null, null));
        }

        /// <summary>Invalid identifiers must fail before touching buffers or performing rank arithmetic.</summary>
        [TestMethod]
        public void InvalidArrayIdentifiers()
        {
            ulong[] output = [71];
            var measure = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_simple_extent_dims));
            var bounds = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_select_bounds));
            var points = LegacyRegressionTests.ArrayMethod<Func<long, ulong, ulong, ulong[], int>>(typeof(H5S), nameof(H5S.get_select_elem_pointlist));
            var blocks = LegacyRegressionTests.ArrayMethod<Func<long, ulong, ulong, ulong[], int>>(typeof(H5S), nameof(H5S.get_select_hyper_blocklist));
            var offset = LegacyRegressionTests.ArrayMethod<Func<long, long[], int>>(typeof(H5S), nameof(H5S.offset_simple));
            var regular = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], ulong[], ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_regular_hyperslab));
            var slab = LegacyRegressionTests.ArrayMethod<Func<long, H5S.seloper_t, ulong[], ulong[], ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.select_hyperslab));
            var elements = LegacyRegressionTests.ArrayMethod<Func<long, H5S.seloper_t, IntPtr, ulong[], int>>(typeof(H5S), nameof(H5S.select_elements));
            var shape = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], int>>(typeof(H5T), nameof(H5T.get_array_dims));
            Assert.IsTrue(measure(-1, output, null) < 0);
            Assert.IsTrue(bounds(-1, output, output) < 0);
            Assert.IsTrue(points(-1, 0, ulong.MaxValue, output) < 0);
            Assert.IsTrue(blocks(-1, 0, ulong.MaxValue, output) < 0);
            Assert.IsTrue(offset(-1, null) < 0);
            Assert.IsTrue(regular(-1, output, null, null, null) < 0);
            Assert.IsTrue(slab(-1, H5S.seloper_t.SET, null, null, null, null) < 0);
            Assert.IsTrue(elements(-1, H5S.seloper_t.SET, IntPtr.Zero, null) < 0);
            Assert.IsTrue(shape(-1, output) < 0);
            Assert.AreEqual(71UL, output[0]);
        }

        /// <summary>Queries an indexed chunk through the optional array overload.</summary>
        private delegate int ChunkInfo(long dataset, long space, ulong index, ulong[] offset, ref uint mask, ref ulong address, ref ulong size);

        /// <summary>Looks up chunk metadata by array coordinates.</summary>
        private delegate int ChunkAt(long dataset, ulong[] offset, ref uint mask, ref ulong address, ref ulong size);

        /// <summary>Gets the stored size at the supplied array coordinates.</summary>
        private delegate int ChunkSize(long dataset, ulong[] offset, ref ulong size);

        /// <summary>Checks raw chunk metadata with optional coordinates and preserves outputs on rank failures.</summary>
        [TestMethod]
        public unsafe void ChunkMetadata()
        {
            using var f = new TestFile();
            var info = LegacyRegressionTests.ArrayMethod<ChunkInfo>(typeof(H5D), nameof(H5D.get_chunk_info));
            var at = LegacyRegressionTests.ArrayMethod<ChunkAt>(typeof(H5D), nameof(H5D.get_chunk_info_by_coord));
            var storage = LegacyRegressionTests.ArrayMethod<ChunkSize>(typeof(H5D), nameof(H5D.get_chunk_storage_size));
            var resize = LegacyRegressionTests.ArrayMethod<Func<long, ulong[], int>>(typeof(H5D), nameof(H5D.set_extent));

            long scalar = f.Create(H5T.NATIVE_INT, f.Space(), name: "scalar");
            ulong[] offset = [2, 0];
            uint mask = 77;
            ulong address = 88, size = 99;
            int value = 123;
            foreach (long invalid in new[] { -1L, scalar })
            {
                Assert.IsTrue(info(invalid, 0, 0, offset, ref mask, ref address, ref size) < 0);
                Assert.IsTrue(at(invalid, offset, ref mask, ref address, ref size) < 0);
                Assert.IsTrue(storage(invalid, offset, ref size) < 0);
                Assert.IsTrue(H5D.write_chunk(invalid, 0, 0, offset, (IntPtr)sizeof(int), (IntPtr)(&value)) < 0);
            }

            Assert.IsTrue(resize(-1, offset) < 0);
            Assert.AreEqual(77u, mask);
            Assert.AreEqual(88UL, address);
            Assert.AreEqual(99UL, size);

            long properties = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(properties, 2, new ulong[] { 1, 1 }));
            long space = f.Space(3, 2);
            long dataset = f.Create(H5T.NATIVE_INT, space, properties);
            Check(H5D.write_chunk(dataset, 0, 0, offset, (IntPtr)sizeof(int), (IntPtr)(&value)));
            Check(storage(dataset, offset, ref size));
            Assert.AreEqual(4UL, size);
            Check(at(dataset, offset, ref mask, ref address, ref size));
            Assert.AreEqual(0u, mask);
            ulong indexedAddress = 0;
            Check(info(dataset, space, 0, null, ref mask, ref indexedAddress, ref size));
            Assert.AreEqual(address, indexedAddress);
            ulong[] coordinates = [99, 99, 99];
            Check(info(dataset, space, 0, coordinates, ref mask, ref indexedAddress, ref size));
            CollectionAssert.AreEqual(new ulong[] { 2, 0, 99 }, coordinates);
        }
    }
}
