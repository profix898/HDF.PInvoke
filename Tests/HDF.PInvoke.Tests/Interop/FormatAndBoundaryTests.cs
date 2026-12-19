using System;
using System.Linq;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks on-disk format changes, selection metadata and size-sensitive output buffers.</summary>
    [TestClass]
    [TestCategory("Interop")]
    public unsafe class FormatAndBoundaryTests
    {
        /// <summary>Converts a current chunk index and superblock, then verifies persisted values.</summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ConvertChunkFormat(bool filtered)
        {
            using var owner = new TestFile();
            long access = owner.List(H5P.FILE_ACCESS);
            Check(H5P.set_libver_bounds(access, H5F.libver_t.V110, H5F.libver_t.V110));
            using var f = new TestFile(access);
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(list, 1, new ulong[] { 4 }));
            if (filtered) Check(H5P.set_deflate(list, 4));
            long dataset = f.Create(H5T.NATIVE_INT, f.Space(9), list);
            var input = Enumerable.Range(20, 9).ToArray();
            fixed (int* p = input)
                Check(H5D.write(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            Check(H5D.flush(dataset));
            var index = default(H5D.chunk_index_t);
            Check(H5D.get_chunk_index_type(dataset, ref index));
            Assert.AreEqual(H5D.chunk_index_t.FARRAY, index);
            Check(H5D.format_convert(dataset));
            Check(H5F.format_convert_super(f.Id));

            f.Reopen();
            dataset = f.Open();
            Check(H5D.get_chunk_index_type(dataset, ref index));
            Assert.AreEqual(H5D.chunk_index_t.BTREE, index);
            var output = new int[9];
            fixed (int* p = output)
                Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            CollectionAssert.AreEqual(input, output);
        }

        /// <summary>Checks datatype serialization for native and file representations.</summary>
        [TestMethod]
        [DataRow("int")]
        [DataRow("float")]
        [DataRow("double")]
        [DataRow("array")]
        public void TypeEncoding(string kind)
        {
            using var f = new TestFile();
            long type = kind switch
            {
                "int" => H5T.STD_U32BE,
                "float" => H5T.IEEE_F32LE,
                "double" => H5T.NATIVE_DOUBLE,
                _ => f.Own(H5T.array_create(H5T.NATIVE_SHORT, 2, new ulong[] { 3, 5 }), H5T.close)
            };
            IntPtr length = default;
            Check(H5T.encode(type, null, ref length));
            var bytes = new byte[length.ToInt32()];
            Check(H5T.encode(type, bytes, ref length));
            long decoded = f.Own(H5T.decode(bytes), H5T.close);
            Assert.IsTrue(H5T.equal(type, decoded) > 0);
            Assert.AreEqual(H5T.get_size(type), H5T.get_size(decoded));
        }

        /// <summary>Reopens an existing object by its native file address and inspects the superblock version.</summary>
        [TestMethod]
        public void NativeAddress()
        {
            using var f = new TestFile();
            long d = f.Create(H5T.NATIVE_INT, f.Space());
            H5O.info_t info = default;
            Check(H5O.get_info(d, ref info));
            long opened = f.Own(H5O.open_by_addr(f.Id, info.addr), H5O.close);
            Assert.AreEqual(H5I.type_t.DATASET, H5I.get_type(opened));
            long list = f.Own(H5F.get_create_plist(f.Id), H5P.close);
            uint super = uint.MaxValue, free = uint.MaxValue, symbol = uint.MaxValue, shared = uint.MaxValue;
            Check(H5P.get_version(list, ref super, ref free, ref symbol, ref shared));
            Assert.IsTrue(super <= 3);
            Assert.AreEqual(0u, free);
            Assert.AreEqual(0u, symbol);
            Assert.AreEqual(0u, shared);
        }

        /// <summary>Checks external-link access list copies and committed type search paths.</summary>
        [TestMethod]
        public void NestedPropertyOwnership()
        {
            using var f = new TestFile();
            long links = f.List(H5P.LINK_ACCESS);
            long access = f.List(H5P.FILE_ACCESS);
            Check(H5P.set_alignment(access, 256, 4096));
            Check(H5P.set_elink_fapl(links, access));
            Check(H5P.set_alignment(access, 32, 512));
            long copy = f.Own(H5P.get_elink_fapl(links), H5P.close);
            ulong threshold = 0, alignment = 0;
            Check(H5P.get_alignment(copy, ref threshold, ref alignment));
            Assert.AreEqual(256UL, threshold);
            Assert.AreEqual(4096UL, alignment);
            long options = f.List(H5P.OBJECT_COPY);
            Check(H5P.set_copy_object(options, H5O.COPY_MERGE_COMMITTED_DTYPE_FLAG));
            Check(H5P.add_merge_committed_dtype_path(options, "/τύπος"));
            Check(H5P.free_merge_committed_dtype_paths(options));
        }

        /// <summary>Checks that failed layout creation leaves no link and a corrected retry succeeds.</summary>
        [TestMethod]
        [DataRow(H5D.layout_t.COMPACT)]
        [DataRow(H5D.layout_t.CONTIGUOUS)]
        public void InvalidFilteredLayout(H5D.layout_t layout)
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_CREATE);
            long space = f.Space(8);
            Check(H5P.set_layout(list, layout));
            Check(H5P.set_deflate(list, 4));
            Assert.IsTrue(H5D.create(f.Id, "data", H5T.NATIVE_INT, space, 0, list) < 0);
            Assert.AreEqual(0, H5L.exists(f.Id, "data"));
            Check(H5P.set_chunk(list, 1, new ulong[] { 4 }));
            f.Create(H5T.NATIVE_INT, space, list);
            Assert.IsTrue(H5L.exists(f.Id, "data") > 0);
        }

#if !HDF_LEGACY
        /// <summary>Checks return lengths and guard bytes around virtual source and prefix names.</summary>
        [TestMethod]
        [DataRow(1)]
        [DataRow(4)]
        [DataRow(32)]
        public void VirtualNames(int capacity)
        {
            using var f = new TestFile();
            long creation = f.List(H5P.DATASET_CREATE);
            long access = f.List(H5P.DATASET_ACCESS);
            Check(H5P.set_virtual(creation, f.Space(3), "file.h5", "/values", f.Space(3)));
            Check(H5P.set_virtual_prefix(access, "prefix/"));
            byte[] buffer = Enumerable.Repeat((byte)123, capacity + 2).ToArray();
            var output = buffer.AsSpan(1, capacity);
            Assert.AreEqual((IntPtr)7, H5P.get_virtual_filename(creation, IntPtr.Zero, output));
            if (capacity > 7) Assert.AreEqual("file.h5", Encoding.UTF8.GetString(output.Slice(0, 7)));
            Assert.AreEqual((IntPtr)7, H5P.get_virtual_dsetname(creation, IntPtr.Zero, output));
            if (capacity > 7) Assert.AreEqual("/values", Encoding.UTF8.GetString(output.Slice(0, 7)));
            Assert.AreEqual((IntPtr)7, H5P.get_virtual_prefix(access, output));
            if (capacity > 7) Assert.AreEqual("prefix/", Encoding.UTF8.GetString(output.Slice(0, 7)));
            Assert.AreEqual((byte)123, buffer[0]);
            Assert.AreEqual((byte)123, buffer[buffer.Length - 1]);
        }

        /// <summary>Validates legacy reference names through the modern span overload.</summary>
        [TestMethod]
        public void ReferenceAndDriverNames()
        {
            using var f = new TestFile();
            f.Create(H5T.NATIVE_INT, f.Space());
            ulong reference = 0;
            Check(H5R.create((IntPtr)(&reference), f.Id, "data", H5R.type_t.OBJECT, -1));
            Span<byte> name = stackalloc byte[6];
            Assert.AreEqual((IntPtr)5, H5R.get_name(f.Id, H5R.type_t.OBJECT, (IntPtr)(&reference), name));
            Assert.AreEqual("/data\0", Encoding.UTF8.GetString(name));
            long access = f.List(H5P.FILE_ACCESS);
            Check(H5P.set_driver_by_name(access, "sec2", null));
            Assert.AreEqual(H5P.get_driver_config_str(access, IntPtr.Zero, UIntPtr.Zero), H5P.get_driver_config_str(access, name));
        }

        /// <summary>Rejects insufficient conversion scratch space before modifying caller data.</summary>
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(31)]
        public void ConversionCapacity(int count)
        {
            byte[] buffer = Enumerable.Repeat((byte)77, count * 8).ToArray();
            Assert.ThrowsExactly<ArgumentException>(() => H5T.convert(H5T.NATIVE_DOUBLE, H5T.NATIVE_INT, (IntPtr)count, buffer.AsSpan(1)));
            Assert.ThrowsExactly<ArgumentException>(() => H5T.convert(H5T.NATIVE_INT, H5T.NATIVE_DOUBLE, (IntPtr)count, buffer.AsSpan(), new byte[count * 8 - 1]));
            Assert.ThrowsExactly<OverflowException>(() => H5T.convert(H5T.NATIVE_INT, H5T.NATIVE_DOUBLE, (IntPtr)(-1), buffer.AsSpan()));
            Assert.IsTrue(buffer.All(x => x == 77));
        }
#endif
    }
}
