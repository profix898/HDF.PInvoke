using System;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Checks property value widths, class membership, copy independence and effective object settings.</summary>
    [TestClass]
    [TestCategory("H5P")]
    public unsafe class PropertyListRoundTripTests
    {
        /// <summary>Chunk dimensions persist on disk while cache parameters follow the list used to reopen the dataset.</summary>
        [TestMethod]
        public void ReopenedDatasetUsesAccessCacheAndStoredChunkShape()
        {
            using var f = new TestFile();
            long create = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(create, 2, new ulong[] { 2, 4 }));
            f.Create(H5T.NATIVE_INT, f.Space(6, 8), create);
            f.Reopen();

            long access = f.List(H5P.DATASET_ACCESS);
            Check(H5P.set_chunk_cache(access, (IntPtr)101, (IntPtr)32768, 0.25));
            long dataset = f.Own(H5D.open(f.Id, "data", access), H5D.close);
            long effective = f.Own(H5D.get_access_plist(dataset), H5P.close);
            long stored = f.Own(H5D.get_create_plist(dataset), H5P.close);
            IntPtr slots = default, bytes = default;
            double weight = 0;
            Check(H5P.get_chunk_cache(effective, ref slots, ref bytes, ref weight));
            Assert.AreEqual((IntPtr)101, slots);
            Assert.AreEqual((IntPtr)32768, bytes);
            Assert.AreEqual(0.25, weight);

            ulong[] shape = [0, 0, 77];
            Assert.AreEqual(2, H5P.get_chunk(stored, 2, shape));
            CollectionAssert.AreEqual(new ulong[] { 2, 4, 77 }, shape);
            Assert.IsTrue(H5P.get_chunk_cache(stored, ref slots, ref bytes, ref weight) < 0);
            Assert.IsTrue(H5E.get_num(H5E.DEFAULT).ToInt64() > 0);
        }

        /// <summary>Reads a property into a caller-provided value of the native width.</summary>
        private delegate int Getter<T>(long list, ref T value);

        /// <summary>Restores the original setting and verifies that the copy retained its own value.</summary>
        private static void RoundTrip<T>(long kind, T value, Func<long, T, int> set, Getter<T> get)
        {
            using var f = new TestFile();
            long list = f.List(kind);
            Assert.IsTrue(H5P.isa_class(list, kind) > 0);
            T original = default;
            Check(get(list, ref original));
            Check(set(list, value));
            long copy = f.Own(H5P.copy(list), H5P.close);
            Assert.IsTrue(H5P.equal(list, copy) > 0);
            Check(set(list, original));
            T actual = default;
            Check(get(copy, ref actual));
            Assert.AreEqual(value, actual);
        }

        /// <summary>Checks the fclose degree setting on a copied property list.</summary>
        [TestMethod]
        public void FcloseDegree() =>
            RoundTrip(H5P.FILE_ACCESS, H5F.close_degree_t.SEMI, H5P.set_fclose_degree, H5P.get_fclose_degree);

        /// <summary>Checks the sieve buf size setting on a copied property list.</summary>
        [TestMethod]
        public void SieveBufSize() =>
            RoundTrip(H5P.FILE_ACCESS, (IntPtr)32768, H5P.set_sieve_buf_size, H5P.get_sieve_buf_size);

        /// <summary>Checks the small data block size setting on a copied property list.</summary>
        [TestMethod]
        public void SmallDataBlockSize() =>
            RoundTrip(H5P.FILE_ACCESS, 8192UL, H5P.set_small_data_block_size, H5P.get_small_data_block_size);

        /// <summary>Checks the meta block size setting on a copied property list.</summary>
        [TestMethod]
        public void MetaBlockSize() =>
            RoundTrip(H5P.FILE_ACCESS, 16384UL, H5P.set_meta_block_size, H5P.get_meta_block_size);

        /// <summary>Checks the elink file cache size setting on a copied property list.</summary>
        [TestMethod]
        public void ElinkFileCacheSize() =>
            RoundTrip(H5P.FILE_ACCESS, 9u, H5P.set_elink_file_cache_size, H5P.get_elink_file_cache_size);

        /// <summary>Checks the family offset setting on a copied property list.</summary>
        [TestMethod]
        public void FamilyOffset() =>
            RoundTrip(H5P.FILE_ACCESS, (1UL << 34) + 7, H5P.set_family_offset, H5P.get_family_offset);

        /// <summary>Checks the gc reference setting on a copied property list.</summary>
        [TestMethod]
        public void GcReference() =>
            RoundTrip(H5P.FILE_ACCESS, 1u, H5P.set_gc_reference, H5P.get_gc_references);

        /// <summary>Checks the istore k setting on a copied property list.</summary>
        [TestMethod]
        public void IstoreK() =>
            RoundTrip(H5P.FILE_CREATE, 19u, H5P.set_istore_k, H5P.get_istore_k);

        /// <summary>Checks the file space page size setting on a copied property list.</summary>
        [TestMethod]
        public void FileSpacePageSize() =>
            RoundTrip(H5P.FILE_CREATE, 16384UL, H5P.set_file_space_page_size, H5P.get_file_space_page_size);

        /// <summary>Checks the nlinks setting on a copied property list.</summary>
        [TestMethod]
        public void Nlinks() =>
            RoundTrip(H5P.LINK_ACCESS, (IntPtr)39, H5P.set_nlinks, H5P.get_nlinks);

        /// <summary>Checks the elink acc flags setting on a copied property list.</summary>
        [TestMethod]
        public void ElinkAccFlags() =>
            RoundTrip(H5P.LINK_ACCESS, H5F.ACC_RDWR, H5P.set_elink_acc_flags, H5P.get_elink_acc_flags);

        /// <summary>Checks the local heap size hint setting on a copied property list.</summary>
        [TestMethod]
        public void LocalHeapSizeHint() =>
            RoundTrip(H5P.GROUP_CREATE, (IntPtr)512, H5P.set_local_heap_size_hint, H5P.get_local_heap_size_hint);

        /// <summary>Checks the link creation order setting on a copied property list.</summary>
        [TestMethod]
        public void LinkCreationOrder() =>
            RoundTrip(H5P.GROUP_CREATE, H5P.CRT_ORDER_TRACKED | H5P.CRT_ORDER_INDEXED, H5P.set_link_creation_order, H5P.get_link_creation_order);

        /// <summary>Checks the attr creation order setting on a copied property list.</summary>
        [TestMethod]
        public void AttrCreationOrder() =>
            RoundTrip(H5P.DATASET_CREATE, H5P.CRT_ORDER_TRACKED, H5P.set_attr_creation_order, H5P.get_attr_creation_order);

        /// <summary>Checks the obj track times setting on a copied property list.</summary>
        [TestMethod]
        public void ObjTrackTimes() =>
            RoundTrip(H5P.DATASET_CREATE, (byte)0, H5P.set_obj_track_times, H5P.get_obj_track_times);

        /// <summary>Checks the copy object setting on a copied property list.</summary>
        [TestMethod]
        public void CopyObject() =>
            RoundTrip(H5P.OBJECT_COPY, H5O.COPY_WITHOUT_ATTR_FLAG, H5P.set_copy_object, H5P.get_copy_object);

        /// <summary>Checks the char encoding setting on a copied property list.</summary>
        [TestMethod]
        public void CharEncoding() =>
            RoundTrip(H5P.ATTRIBUTE_CREATE, H5T.cset_t.UTF8, H5P.set_char_encoding, H5P.get_char_encoding);

        /// <summary>Checks the create intermediate group setting on a copied property list.</summary>
        [TestMethod]
        public void CreateIntermediateGroup() =>
            RoundTrip(H5P.LINK_CREATE, 1u, H5P.set_create_intermediate_group, H5P.get_create_intermediate_group);

        /// <summary>Checks the hyper vector size setting on a copied property list.</summary>
        [TestMethod]
        public void HyperVectorSize() =>
            RoundTrip(H5P.DATASET_XFER, (IntPtr)1234, H5P.set_hyper_vector_size, H5P.get_hyper_vector_size);

        /// <summary>Checks the virtual printf gap setting on a copied property list.</summary>
        [TestMethod]
        public void VirtualPrintfGap() =>
            RoundTrip(H5P.DATASET_ACCESS, 19UL, H5P.set_virtual_printf_gap, H5P.get_virtual_printf_gap);

        /// <summary>Checks the virtual view setting on a copied property list.</summary>
        [TestMethod]
        public void VirtualView() =>
            RoundTrip(H5P.DATASET_ACCESS, H5D.vds_view_t.FIRST_MISSING, H5P.set_virtual_view, H5P.get_virtual_view);

        /// <summary>Checks cache settings on both file and dataset access lists.</summary>
        [TestMethod]
        [DataRow(true, 0.125)]
        [DataRow(false, 0.75)]
        public void Cache(bool file, double weight)
        {
            using var f = new TestFile();
            long list = f.List(file ? H5P.FILE_ACCESS : H5P.DATASET_ACCESS);
            IntPtr slots = default, bytes = default;
            double actual = 0;
            if (file)
            {
                int unused = 0;
                Check(H5P.set_cache(list, 0, (IntPtr)1031, (IntPtr)65536, weight));
                Check(H5P.get_cache(list, ref unused, ref slots, ref bytes, ref actual));
            }
            else
            {
                Check(H5P.set_chunk_cache(list, (IntPtr)1031, (IntPtr)65536, weight));
                Check(H5P.get_chunk_cache(list, ref slots, ref bytes, ref actual));
            }

            Assert.AreEqual((IntPtr)1031, slots);
            Assert.AreEqual((IntPtr)65536, bytes);
            Assert.AreEqual(weight, actual);
        }

        /// <summary>Creates intermediate groups and verifies creation settings on the resulting group.</summary>
        [TestMethod]
        public void GroupCreation()
        {
            using var f = new TestFile();
            long links = f.List(H5P.LINK_CREATE);
            long groups = f.List(H5P.GROUP_CREATE);
            Check(H5P.set_create_intermediate_group(links, 1));
            Check(H5P.set_link_creation_order(groups, H5P.CRT_ORDER_TRACKED));
            Check(H5P.set_link_phase_change(groups, 20, 10));
            Check(H5P.set_attr_phase_change(groups, 16, 8));
            Check(H5P.set_est_link_info(groups, 42, 17));
            long group = f.Own(H5G.create(f.Id, "first/second", links, groups), H5G.close);
            long actual = f.Own(H5G.get_create_plist(group), H5P.close);
            uint first = 0, second = 0;
            Check(H5P.get_link_creation_order(actual, ref first));
            Assert.AreEqual(H5P.CRT_ORDER_TRACKED, first);
            Check(H5P.get_link_phase_change(actual, ref first, ref second));
            Assert.AreEqual(20u, first);
            Assert.AreEqual(10u, second);
            Check(H5P.get_attr_phase_change(actual, ref first, ref second));
            Assert.AreEqual(16u, first);
            Assert.AreEqual(8u, second);
            Check(H5P.get_est_link_info(actual, ref first, ref second));
            Assert.AreEqual(42u, first);
            Assert.AreEqual(17u, second);
        }

        /// <summary>Applies an expression during a real read without modifying the stored values.</summary>
        [TestMethod]
        public void DataTransform()
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_XFER);
            Check(H5P.set_data_transform(list, "x*2+1"));
            var text = new StringBuilder(32);
            Assert.AreEqual((IntPtr)5, H5P.get_data_transform(list, text, (IntPtr)32));
            Assert.AreEqual("x*2+1", text.ToString());
#if !HDF_LEGACY
            byte[] bytes = new byte[6];
            Assert.AreEqual((IntPtr)5, H5P.get_data_transform(list, bytes.AsSpan()));
            Assert.AreEqual("x*2+1\0", Encoding.ASCII.GetString(bytes));
#endif
            long dataset = f.Create(H5T.NATIVE_INT, f.Space());
            int value = 9;
            Check(H5D.write(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)(&value)));
            Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, list, (IntPtr)(&value)));
            Assert.AreEqual(19, value);
            Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)(&value)));
            Assert.AreEqual(9, value);
        }

        /// <summary>Verifies 64-bit alignment thresholds, page sizes and separate raw and metadata percentages.</summary>
        [TestMethod]
        public void FileSpace()
        {
            using var f = new TestFile();
            long access = f.List(H5P.FILE_ACCESS);
            long create = f.List(H5P.FILE_CREATE);
            Check(H5P.set_alignment(access, 1UL << 33, 4096));
            ulong threshold = 0, alignment = 0;
            Check(H5P.get_alignment(access, ref threshold, ref alignment));
            Assert.AreEqual(1UL << 33, threshold);
            Assert.AreEqual(4096UL, alignment);
            Check(H5P.set_file_space_strategy(create, H5F.fspace_strategy_t.PAGE, 1, 727));
            byte persist = 0;
            var strategy = default(H5F.fspace_strategy_t);
            Check(H5P.get_file_space_strategy(create, ref strategy, ref persist, ref threshold));
            Assert.AreEqual(H5F.fspace_strategy_t.PAGE, strategy);
            Assert.AreEqual((byte)1, persist);
            Assert.AreEqual(727UL, threshold);
            Check(H5P.set_page_buffer_size(access, (IntPtr)65536, 20, 30));
            IntPtr size = default;
            uint meta = 0, raw = 0;
            Check(H5P.get_page_buffer_size(access, ref size, ref meta, ref raw));
            Assert.AreEqual((IntPtr)65536, size);
            Assert.AreEqual(20u, meta);
            Assert.AreEqual(30u, raw);
        }

        /// <summary>Checks message sharing and B-tree configuration.</summary>
        [TestMethod]
        public void SharedMessages()
        {
            using var f = new TestFile();
            long list = f.List(H5P.FILE_CREATE);
            Check(H5P.set_shared_mesg_nindexes(list, 1));
            Check(H5P.set_shared_mesg_index(list, 0, H5O.SHMESG_DTYPE_FLAG, 32));
            Check(H5P.set_shared_mesg_phase_change(list, 22, 12));
            uint x = 0, y = 0;
            Check(H5P.get_shared_mesg_nindexes(list, ref x));
            Assert.AreEqual(1u, x);
            Check(H5P.get_shared_mesg_index(list, 0, ref x, ref y));
            Assert.AreEqual(H5O.SHMESG_DTYPE_FLAG, x);
            Assert.AreEqual(32u, y);
            Check(H5P.get_shared_mesg_phase_change(list, ref x, ref y));
            Assert.AreEqual(22u, x);
            Assert.AreEqual(12u, y);
            Check(H5P.set_sym_k(list, 12, 8));
            Check(H5P.get_sym_k(list, ref x, ref y));
            Assert.AreEqual(12u, x);
            Assert.AreEqual(8u, y);
            Check(H5P.set_sizes(list, (IntPtr)8, (IntPtr)4));
            IntPtr address = default, length = default;
            Check(H5P.get_sizes(list, ref address, ref length));
            Assert.AreEqual((IntPtr)8, address);
            Assert.AreEqual((IntPtr)4, length);
        }

        /// <summary>Checks transfer buffer sizes and B-tree split ratios.</summary>
        [TestMethod]
        public void TransferOptions()
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_XFER);
            Check(H5P.set_buffer(list, 32768, IntPtr.Zero, IntPtr.Zero));
            IntPtr conversion = default, background = default;
            Assert.AreEqual(32768UL, H5P.get_buffer(list, ref conversion, ref background));
            Assert.AreEqual(IntPtr.Zero, conversion);
            Assert.AreEqual(IntPtr.Zero, background);
            Check(H5P.set_btree_ratios(list, 0.25, 0.5, 0.75));
            double left = 0, middle = 0, right = 0;
            Check(H5P.get_btree_ratios(list, ref left, ref middle, ref right));
            Assert.AreEqual(0.25, left);
            Assert.AreEqual(0.5, middle);
            Assert.AreEqual(0.75, right);
        }
    }
}
