using System;
using System.Linq;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Verifies multidimensional selection ordering, partial writes and untouched memory.</summary>
    [TestClass]
    [TestCategory("H5D")]
    public unsafe class DatasetSelectionTests
    {
        /// <summary>Maps a 2D file selection to a packed vector, then writes only those elements.</summary>
        [TestMethod]
        [DataRow("points")]
        [DataRow("stride")]
        [DataRow("union")]
        [DataRow("rectangle")]
        [DataRow("none")]
        public void PartialTransfer(string pattern)
        {
            using var f = new TestFile();
            long space = f.Space(5, 7);
            long dataset = f.Create(H5T.NATIVE_INT, space);
            int[] values = Enumerable.Range(0, 35).ToArray();
            fixed (int* p = values)
                Check(H5D.write(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));

            int[] indices;
            switch (pattern)
            {
                case "points":
                    Check(H5S.select_elements(space, H5S.seloper_t.SET, (IntPtr)3, new ulong[] { 4, 6, 0, 1, 2, 0 }));
                    indices = [34, 1, 14];
                    break;
                case "stride":
                    Check(H5S.select_hyperslab(space, H5S.seloper_t.SET, new ulong[] { 0, 1 }, new ulong[] { 2, 3 }, new ulong[] { 3, 2 }, null));
                    indices = [1, 4, 15, 18, 29, 32];
                    break;
                case "union":
                    Check(H5S.select_hyperslab(space, H5S.seloper_t.SET, new ulong[] { 3, 0 }, null, new ulong[] { 1, 2 }, null));
                    Check(H5S.select_hyperslab(space, H5S.seloper_t.OR, new ulong[] { 0, 2 }, null, new ulong[] { 1, 2 }, null));
                    indices = [2, 3, 21, 22];
                    break;
                case "rectangle":
                    Check(H5S.select_hyperslab(space, H5S.seloper_t.SET, new ulong[] { 1, 2 }, null, new ulong[] { 2, 3 }, null));
                    indices = [9, 10, 11, 16, 17, 18];
                    break;
                default:
                    Check(H5S.select_none(space));
                    indices = [];
                    break;
            }

            long memory = f.Space((ulong)indices.Length);
            int[] buffer = Enumerable.Repeat(-1, indices.Length + 2).ToArray();
#if HDF_LEGACY
            fixed (int* p = &buffer[1])
                Check(H5D.read(dataset, H5T.NATIVE_INT, memory, space, 0, (IntPtr)p));
#else
            if (indices.Length > 0)
            {
                Assert.ThrowsExactly<ArgumentException>(() => H5D.read(dataset, H5T.NATIVE_INT, H5S.BLOCK, space, 0, buffer.AsSpan(1, indices.Length - 1)));
                Assert.IsTrue(buffer.All(x => x == -1));
            }
            Check(H5D.read(dataset, H5T.NATIVE_INT, H5S.BLOCK, space, 0, buffer.AsSpan(1, indices.Length)));
#endif
            Assert.AreEqual(-1, buffer[0]);
            Assert.AreEqual(-1, buffer[buffer.Length - 1]);
            for (int i = 0; i < indices.Length; i++)
            {
                Assert.AreEqual(indices[i], buffer[i + 1]);
                buffer[i + 1] = values[indices[i]] = -100 - i;
            }
            fixed (int* p = &buffer[1])
                Check(H5D.write(dataset, H5T.NATIVE_INT, memory, space, 0, (IntPtr)p));

            f.Reopen();
            var output = new int[35];
            fixed (int* p = output)
                Check(H5D.read(f.Open(), H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            CollectionAssert.AreEqual(values, output);
        }

#if !HDF_LEGACY
        /// <summary>Missing transfer selections must fail before native I/O, even with an explicit memory space.</summary>
        [TestMethod]
        public void MissingTransferSelection()
        {
            using var f = new TestFile();
            long space = f.Space(1);
            long dataset = f.Create(H5T.NATIVE_INT, space);
            long type = H5T.NATIVE_INT;
            int[] data = [42];

            foreach (long transfer in new long[] { H5P.DEFAULT, f.List(H5P.DATASET_XFER), f.List(H5P.FILE_ACCESS) })
            {
                foreach (long memory in new long[] { H5S.ALL, H5S.BLOCK, space })
                {
                    Assert.IsTrue(H5D.read(dataset, type, memory, H5S.PLIST, transfer, data.AsSpan()) < 0);
                    Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
                    Assert.AreEqual(42, data[0]);
                    Assert.IsTrue(H5D.write<int>(dataset, type, memory, H5S.PLIST, transfer, data) < 0);
                    Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
                }
            }

            Check(H5D.read(dataset, type, 0, 0, 0, data.AsSpan()));
            Assert.AreEqual(0, data[0]);
        }

        /// <summary>Checks that transfer-list selections pack only the requested elements.</summary>
        [TestMethod]
        public void TransferListAndBlock()
        {
            using var f = new TestFile();
            long space = f.Space(1);
            Check(H5S.set_extent_simple(space, [5, 7]));
            Assert.ThrowsExactly<ArgumentException>(() => H5S.set_extent_simple(space, [5, 7], [5]));
            long dataset = f.Create(H5T.NATIVE_INT, space);
            Check(H5D.write<int>(dataset, H5T.NATIVE_INT, 0, 0, 0, Enumerable.Range(0, 35).ToArray()));
            long transfer = f.List(H5P.DATASET_XFER);
            Check(H5P.set_dataset_io_hyperslab_selection(transfer, 2, H5S.seloper_t.SET, [0, 1], [2, 3], [3, 2]));
            // The native transfer list has no selection getter. Validation requires full capacity.
            int[] data = Enumerable.Repeat(-1, 35).ToArray();
            Assert.ThrowsExactly<ArgumentException>(() => H5D.read(dataset, H5T.NATIVE_INT, H5S.BLOCK, H5S.PLIST, transfer, data.AsSpan(0, 6)));
            long copied = H5P.copy(transfer);
            Assert.IsTrue(copied >= 0);
            try
            {
                Check(H5D.read(dataset, H5T.NATIVE_INT, H5S.BLOCK, H5S.PLIST, copied, data.AsSpan()));
            }
            finally
            {
                Check(H5P.close(copied));
            }

            CollectionAssert.AreEqual(new[] { 1, 4, 15, 18, 29, 32 }, data.Take(6).ToArray());
            Assert.IsTrue(data.Skip(6).All(value => value == -1));

            Check(H5S.select_hyperslab(space, H5S.seloper_t.SET, [0, 1], [2, 3], [3, 2]));
            ulong[] stride = new ulong[2];
            Check(H5S.get_regular_hyperslab(space, default, stride.AsSpan(), default, default));
            CollectionAssert.AreEqual(new ulong[] { 2, 3 }, stride);
            Assert.ThrowsExactly<ArgumentException>(() => H5S.H5Sget_regular_hyperslab(space, default, stride.AsSpan(0, 1), default, default));
            var all = Enumerable.Repeat(9, 35).ToArray();
            Check(H5D.fill(all.AsSpan(), H5T.NATIVE_INT, space));
            Assert.AreEqual(6, all.Count(n => n == 0));
            Assert.AreEqual(29, all.Count(n => n == 9));
        }

        /// <summary>Checks every argument length before dispatching to multi-dataset I/O.</summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        public void MultiLengthMismatch(int argument)
        {
            long[] pair = [0, 0];
            IntPtr[] buffers = new IntPtr[2];
            int Length(int index) => argument == index ? 1 : 2;
            Assert.ThrowsExactly<ArgumentException>(() => H5D.read_multi(pair.AsSpan(0, Length(0)), pair.AsSpan(0, Length(1)), pair.AsSpan(0, Length(2)), pair.AsSpan(0, Length(3)), 0, buffers.AsSpan(0, Length(4))));
            Assert.ThrowsExactly<ArgumentException>(() => H5D.write_multi(pair.AsSpan(0, Length(0)), pair.AsSpan(0, Length(1)), pair.AsSpan(0, Length(2)), pair.AsSpan(0, Length(3)), 0, buffers.AsSpan(0, Length(4))));
        }

        /// <summary>Uses distinct native types and reverses the order on read.</summary>
        [TestMethod]
        public void MultipleDatasets()
        {
            using var f = new TestFile();
            long a = f.Create(H5T.NATIVE_INT, f.Space());
            long b = f.Create(H5T.NATIVE_DOUBLE, f.Space(), name: "other");
            int x = 33;
            double y = 2.5;
            ReadOnlySpan<long> spaces = [0, 0];
            Check(H5D.write_multi([a, b], [H5T.NATIVE_INT, H5T.NATIVE_DOUBLE], spaces, spaces, 0, [(IntPtr)(&x), (IntPtr)(&y)]));
            x = 0;
            y = 0;
            Check(H5D.read_multi([b, a], [H5T.NATIVE_DOUBLE, H5T.NATIVE_INT], spaces, spaces, 0, [(IntPtr)(&y), (IntPtr)(&x)]));
            Assert.AreEqual(33, x);
            Assert.AreEqual(2.5, y);
        }
#endif
    }
}
