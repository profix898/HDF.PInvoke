using System;
using System.Linq;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks numeric transfers across storage layouts and independently opened handles.</summary>
    [TestClass]
    [TestCategory("H5D")]
    public unsafe class DatasetRoundTripTests
    {
        /// <summary>Persists primitive values through dataset and attribute APIs and checks untouched guards.</summary>
        [TestMethod]
        [DataRow("byte")]
        [DataRow("sbyte")]
        [DataRow("short")]
        [DataRow("ushort")]
        [DataRow("int")]
        [DataRow("uint")]
        [DataRow("long")]
        [DataRow("ulong")]
        [DataRow("float")]
        [DataRow("double")]
        public void NumericExtremes(string kind)
        {
            switch (kind)
            {
                case "byte": RoundTrip<byte>(H5T.NATIVE_UCHAR, [byte.MinValue, 0, 1, byte.MaxValue]); break;
                case "sbyte": RoundTrip<sbyte>(H5T.NATIVE_SCHAR, [sbyte.MinValue, 0, 1, sbyte.MaxValue]); break;
                case "short": RoundTrip<short>(H5T.NATIVE_SHORT, [short.MinValue, 0, 1, short.MaxValue]); break;
                case "ushort": RoundTrip<ushort>(H5T.NATIVE_USHORT, [ushort.MinValue, 0, 1, ushort.MaxValue]); break;
                case "int": RoundTrip<int>(H5T.NATIVE_INT, [int.MinValue, 0, 1, int.MaxValue]); break;
                case "uint": RoundTrip<uint>(H5T.NATIVE_UINT, [uint.MinValue, 0, 1, uint.MaxValue]); break;
                case "long": RoundTrip<long>(H5T.NATIVE_LLONG, [long.MinValue, 0, 1, long.MaxValue]); break;
                case "ulong": RoundTrip<ulong>(H5T.NATIVE_ULLONG, [ulong.MinValue, 0, 1, ulong.MaxValue]); break;
                case "float": RoundTrip<float>(H5T.NATIVE_FLOAT, [float.MinValue, 0, 1, float.MaxValue, float.NegativeInfinity, float.PositiveInfinity, float.NaN, -0.0f]); break;
                case "double": RoundTrip<double>(H5T.NATIVE_DOUBLE, [double.MinValue, 0, 1, double.MaxValue, double.NegativeInfinity, double.PositiveInfinity, double.NaN, -0.0d]); break;
                default: Assert.Fail(kind); break;
            }
        }

        /// <summary>Uses distinct write and read paths and compares the underlying bytes.</summary>
        private static void RoundTrip<T>(long type, T[] values) where T : unmanaged
        {
            using var f = new TestFile();
            long space = f.Space(2, (ulong)values.Length / 2);
            long dataset = f.Create(type, space);
            long attribute = f.Own(H5A.create(dataset, "limits", type, space), H5A.close);
            fixed (T* p = values)
            {
#if HDF_LEGACY
                Check(H5D.write(dataset, type, 0, 0, 0, (IntPtr)p));
#else
                Check(H5D.write<T>(dataset, type, 0, 0, 0, values.AsSpan()));
#endif
                Check(H5A.write(attribute, type, (IntPtr)p));
            }

            f.Reopen();
            dataset = f.Open();
            attribute = f.Own(H5A.open(dataset, "limits"), H5A.close);
            var actual = Enumerable.Repeat(values[2], values.Length + 2).ToArray();
            var limits = new T[values.Length];
            fixed (T* p = &actual[1], q = limits, expected = values)
            {
                Check(H5D.read(dataset, type, 0, 0, 0, (IntPtr)p));
#if HDF_LEGACY
                Check(H5A.read(attribute, type, (IntPtr)q));
#else
                Check(H5A.read(attribute, type, limits.AsSpan()));
#endif
                // Compare the representation too, including the sign of floating-point zero.
                for (int i = 0; i < sizeof(T) * values.Length; i++)
                {
                    Assert.AreEqual(((byte*)expected)[i], ((byte*)p)[i]);
                    Assert.AreEqual(((byte*)expected)[i], ((byte*)q)[i]);
                }
            }

            Assert.AreEqual(values[2], actual[0]);
            Assert.AreEqual(values[2], actual[actual.Length - 1]);
        }

        /// <summary>Checks row-major ordering and extents including scalar and empty datasets.</summary>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        public void Shapes(int scenario)
        {
            using var f = new TestFile();
            ulong[] shape = scenario switch { 0 => [], 1 => [1], 2 => [0, 3], 3 => [3, 5, 7], _ => [129, 65] };
            int count = shape.Aggregate(1, (n, extent) => n * (int)extent);
            int[] values = Enumerable.Range(0, count).Select(i => 7 * i - 11).ToArray();
            long dataset = f.Create(H5T.STD_I32BE, f.Space(shape));
            fixed (int* p = values)
                Check(H5D.write(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));

            f.Reopen();
            dataset = f.Open();
            long space = f.Own(H5D.get_space(dataset), H5S.close);
            var dimensions = new ulong[shape.Length];
            Assert.AreEqual(shape.Length, H5S.get_simple_extent_dims(space, dimensions, null));
            CollectionAssert.AreEqual(shape, dimensions);
            var output = new int[count];
#if HDF_LEGACY
            fixed (int* p = output)
                Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
#else
            Check(H5D.read<int>(dataset, H5T.NATIVE_INT, 0, 0, 0, output));
#endif
            CollectionAssert.AreEqual(values, output);
        }

        /// <summary>Appends across partial chunks, then checks the filter pipeline and unwritten tail.</summary>
        [TestMethod]
        [DataRow(false, false, false)]
        [DataRow(true, false, false)]
        [DataRow(false, true, false)]
        [DataRow(false, false, true)]
        [DataRow(true, true, false)]
        [DataRow(true, true, true)]
        public void Append(bool shuffle, bool compress, bool checksum)
        {
            using var f = new TestFile();
            long space = f.Own(H5S.create_simple(2, new ulong[] { 0, 3 }, new ulong[] { H5S.UNLIMITED, 3 }), H5S.close);
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_layout(list, H5D.layout_t.CHUNKED));
            Check(H5P.set_chunk(list, 2, new ulong[] { 16, 3 }));
            Check(H5P.set_fill_time(list, H5D.fill_time_t.ALLOC));
            Check(H5P.set_alloc_time(list, H5D.alloc_time_t.INCR));
            int fill = -17;
            Check(H5P.set_fill_value(list, H5T.NATIVE_INT, (IntPtr)(&fill)));
            var pipeline = new System.Collections.Generic.List<H5Z.filter_t>();
            if (shuffle) { Check(H5P.set_shuffle(list)); pipeline.Add(H5Z.filter_t.SHUFFLE); }
            if (compress) { Check(H5P.set_deflate(list, 6)); pipeline.Add(H5Z.filter_t.DEFLATE); }
            if (checksum) { Check(H5P.set_fletcher32(list)); pipeline.Add(H5Z.filter_t.FLETCHER32); }
            Assert.IsTrue(H5P.all_filters_avail(list) > 0);
            long dataset = f.Create(H5T.NATIVE_INT, space, list);

            // A dataspace obtained before resizing still describes the old extent.
            int rows = 0;
            foreach (int batch in new[] { 100, 73 })
            {
                Check(H5D.set_extent(dataset, new ulong[] { (ulong)(rows + batch), 3 }));
                long current = f.Own(H5D.get_space(dataset), H5S.close);
                Check(H5S.select_hyperslab(current, H5S.seloper_t.SET, new ulong[] { (ulong)rows, 0 }, null, new ulong[] { (ulong)batch, 3 }, null));
                int[] block = Enumerable.Range(rows * 3, batch * 3).ToArray();
                fixed (int* p = block)
                    Check(H5D.write(dataset, H5T.NATIVE_INT, f.Space((ulong)batch, 3), current, 0, (IntPtr)p));
                rows += batch;
            }
            Check(H5D.set_extent(dataset, new ulong[] { 198, 3 }));

            f.Reopen();
            dataset = f.Open();
            list = f.Own(H5D.get_create_plist(dataset), H5P.close);
            Assert.AreEqual(H5D.layout_t.CHUNKED, H5P.get_layout(list));
            var chunk = new ulong[2];
            Assert.AreEqual(2, H5P.get_chunk(list, 2, chunk));
            CollectionAssert.AreEqual(new ulong[] { 16, 3 }, chunk);
            var index = default(H5D.chunk_index_t);
            Check(H5D.get_chunk_index_type(dataset, ref index));
            Assert.AreEqual(pipeline.Count, H5P.get_nfilters(list));
            for (int i = 0; i < pipeline.Count; i++)
            {
                uint flags = 0, config = 0;
                IntPtr count = (IntPtr)8;
                var parameters = new uint[8];
                Assert.AreEqual(pipeline[i], H5P.get_filter(list, (uint)i, ref flags, ref count, parameters, IntPtr.Zero, null, ref config));
                if (pipeline[i] == H5Z.filter_t.DEFLATE) Assert.AreEqual(6u, parameters[0]);
            }

            var status = default(H5D.fill_value_t);
            var alloc = default(H5D.alloc_time_t);
            var time = default(H5D.fill_time_t);
            Check(H5P.H5Pfill_value_defined(list, ref status));
            Check(H5P.fill_value_defined(list, ref status));
            Check(H5P.get_alloc_time(list, ref alloc));
            Check(H5P.get_fill_time(list, ref time));
            Assert.AreEqual(H5D.fill_value_t.USER_DEFINED, status);
            Assert.AreEqual(H5D.alloc_time_t.INCR, alloc);
            Assert.AreEqual(H5D.fill_time_t.ALLOC, time);
            int stored = 0;
            Check(H5P.get_fill_value(list, H5T.NATIVE_INT, (IntPtr)(&stored)));
            Assert.AreEqual(fill, stored);
            var actual = new int[198 * 3];
            fixed (int* p = actual)
                Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            CollectionAssert.AreEqual(Enumerable.Range(0, 519).Concat(Enumerable.Repeat(fill, 75)).ToArray(), actual);
        }
    }
}
