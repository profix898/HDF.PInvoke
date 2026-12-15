using System;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Exercises private properties, serial drivers, plugin state and file metadata.</summary>
    [TestClass]
    public unsafe class SpecializedPropertyTests
    {
        /// <summary>Checks the packaged Windows driver and the optional direct I/O export pair.</summary>
        [TestMethod]
        public void OptionalDrivers()
        {
            using var f = new TestFile();
            long access = f.List(H5P.FILE_ACCESS);
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Check(H5P.set_fapl_windows(access));
            }
            else
            {
                Assert.ThrowsExactly<PlatformNotSupportedException>(() => H5P.set_fapl_windows(access));
            }

            IntPtr alignment = default, block = default, buffer = default;
            try
            {
                Check(H5P.set_fapl_direct(access, (IntPtr)4096, (IntPtr)4096, (IntPtr)16384));
            }
            catch (PlatformNotSupportedException)
            {
                Assert.ThrowsExactly<PlatformNotSupportedException>(() => H5P.get_fapl_direct(access, ref alignment, ref block, ref buffer));
                return;
            }

            Check(H5P.get_fapl_direct(access, ref alignment, ref block, ref buffer));
            Assert.AreEqual((IntPtr)4096, alignment);
            Assert.AreEqual((IntPtr)4096, block);
            Assert.AreEqual((IntPtr)16384, buffer);
        }

        /// <summary>Switches a file access list from the logging driver back to a borrowed sec2 identifier.</summary>
        [TestMethod]
        public void DriverReplacement()
        {
            using var f = new TestFile();
            long list = f.List(H5P.FILE_ACCESS);
            Check(H5P.set_fapl_sec2(list));
            long driver = H5P.get_driver(list);
            Check(H5P.set_fapl_log(list, null, 0, IntPtr.Zero));
            Assert.AreNotEqual(driver, H5P.get_driver(list));
            Check(H5P.set_driver(list, driver, IntPtr.Zero));
            Assert.AreEqual(driver, H5P.get_driver(list));
        }

        /// <summary>Checks both representations of the persistent free-space policy.</summary>
        [TestMethod]
        [DataRow(H5F.file_space_type_t.ALL)]
        [DataRow(H5F.file_space_type_t.ALL_PERSIST)]
        public void LegacySpaceStrategy(H5F.file_space_type_t expected)
        {
            using var f = new TestFile();
            long list = f.List(H5P.FILE_CREATE);
            Check(H5P.set_file_space(list, expected, 17));
            H5F.file_space_type_t actual = default;
            ulong threshold = 0;
            Check(H5P.get_file_space(list, ref actual, ref threshold));
            Assert.AreEqual(expected, actual);
            Assert.AreEqual(17UL, threshold);
        }

        /// <summary>Checks registration and removal on a temporary transfer list.</summary>
        [TestMethod]
        public void FilterFailureCallback()
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_XFER);
            Check(H5P.set_filter_callback(list, static (_, _, _, _) => H5Z.cb_return_t.FAIL, IntPtr.Zero));
            Check(H5P.set_filter_callback(list, null, IntPtr.Zero));
        }

        /// <summary>Checks custom class, per-instance overrides, copy and removal.</summary>
        [TestMethod]
        public void UserProperties()
        {
            using var f = new TestFile();
            long cls = f.Own(H5P.create_class(H5P.ROOT, "measurements", null, default, null, default, null, default), H5P.close_class);
            int value = 42;
            Check(H5P.register(cls, "rate", (IntPtr)4, (IntPtr)(&value), null, null, null, null, null, null, null));
            long list = f.List(cls);
            long actual = f.Own(H5P.get_class(list), H5P.close_class);
            long parent = f.Own(H5P.get_class_parent(actual), H5P.close_class);
            Assert.IsTrue(H5P.equal(parent, H5P.ROOT) > 0);
            IntPtr name = H5P.get_class_name(actual);
            try { Assert.AreEqual("measurements", Marshal.PtrToStringAnsi(name)); }
            finally { Check(H5.free_memory(name)); }

            int result = 0;
            Check(H5P.get(list, "rate", (IntPtr)(&result)));
            Assert.AreEqual(42, result);
            value = 51;
            Check(H5P.set(list, "rate", (IntPtr)(&value)));
            Check(H5P.insert(list, "temporary", (IntPtr)4, (IntPtr)(&value), null, null, null, null, null, null));
            IntPtr count = default, size = default;
            Check(H5P.get_nprops(list, ref count));
            Assert.AreEqual((IntPtr)2, count);
            Check(H5P.get_size(list, "rate", ref size));
            Assert.AreEqual((IntPtr)4, size);
            long copy = f.List(cls);
            Check(H5P.copy_prop(copy, list, "temporary"));
            Check(H5P.remove(list, "temporary"));
            Assert.AreEqual(0, H5P.exist(list, "temporary"));
            Assert.IsTrue(H5P.exist(copy, "temporary") > 0);
            Check(H5P.get(list, "rate", (IntPtr)(&result)));
            Assert.AreEqual(51, result);
            Check(H5P.unregister(cls, "rate"));
            Assert.AreEqual(0, H5P.exist(cls, "rate"));
        }

        /// <summary>Configures serial drivers without depending on optional platform libraries.</summary>
        [TestMethod]
        [DataRow("core")]
        [DataRow("family")]
        [DataRow("split")]
        [DataRow("stdio")]
        [DataRow("sec2")]
        public void FileDriver(string driver)
        {
            using var f = new TestFile();
            long list = f.List(H5P.FILE_ACCESS);
            switch (driver)
            {
                case "core":
                    Check(H5P.set_fapl_core(list, (IntPtr)8192, 0));
                    Check(H5P.set_core_write_tracking(list, 1, (IntPtr)4096));
                    byte backing = 1, tracking = 0;
                    IntPtr increment = default, page = default;
                    Check(H5P.get_fapl_core(list, ref increment, ref backing));
                    Check(H5P.get_core_write_tracking(list, ref tracking, ref page));
                    Assert.AreEqual((IntPtr)8192, increment);
                    Assert.AreEqual((byte)0, backing);
                    Assert.AreEqual((byte)1, tracking);
                    Assert.AreEqual((IntPtr)4096, page);
                    Assert.AreNotEqual(IntPtr.Zero, H5P.get_driver_info(list));
                    break;
                case "family":
                    Check(H5P.set_fapl_family(list, 1UL << 34, f.List(H5P.FILE_ACCESS)));
                    ulong memberSize = 0;
                    long member = -1;
                    Check(H5P.get_fapl_family(list, ref memberSize, ref member));
                    f.Own(member, H5P.close);
                    Assert.AreEqual(1UL << 34, memberSize);
                    break;
                case "split": Check(H5P.set_fapl_split(list, ".meta", 0, ".raw", 0)); break;
                case "stdio": Check(H5P.set_fapl_stdio(list)); break;
                case "sec2": Check(H5P.set_fapl_sec2(list)); break;
                default: Assert.Fail(driver); break;
            }
            Assert.IsTrue(H5P.get_driver(list) >= 0);
        }

        /// <summary>Checks unallocated external storage metadata without creating an external file.</summary>
        [TestMethod]
        public void ExternalStorage()
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_external(list, "外部.bin", (IntPtr)1024, 1UL << 33));
            Assert.AreEqual(1, H5P.get_external_count(list));
            var name = new byte[64];
            IntPtr offset = default;
            ulong size = 0;
            Check(H5P.get_external(list, 0, (IntPtr)name.Length, name, ref offset, ref size));
            Assert.AreEqual("外部.bin", Encoding.UTF8.GetString(name).TrimEnd('\0'));
            Assert.AreEqual((IntPtr)1024, offset);
            Assert.AreEqual(1UL << 33, size);
        }

        /// <summary>Restores the process-wide plugin path and mask even after a failed assertion.</summary>
        [TestMethod]
        [DoNotParallelize]
        public void PluginSearchOrder()
        {
            uint count = 0;
            int original = 0;
            Check(H5PL.size(ref count));
            Check(H5PL.get_loading_state(ref original));
            int added = 0;
            try
            {
                Check(H5PL.set_loading_state(0));
                int current = -1;
                Check(H5PL.get_loading_state(ref current));
                Assert.AreEqual(0, current);
                Check(H5PL.prepend("first"));
                added++;
                Check(H5PL.insert("second", 0));
                added++;
                Check(H5PL.replace("étage", 1));
                var buffer = new StringBuilder(32);
                Assert.AreEqual((IntPtr)6, H5PL.get(1, buffer, (IntPtr)32));
                Assert.AreEqual("étage", buffer.ToString());
#if !HDF_LEGACY
                Assert.AreEqual("second", H5PL.get(0));
#endif
            }
            finally
            {
                Check(H5PL.set_loading_state(original));
                while (added-- > 0) Check(H5PL.remove(0));
            }

            uint after = 0;
            Check(H5PL.size(ref after));
            Assert.AreEqual(count, after);
        }

        /// <summary>Checks free sections, metadata logging status and dataset creation hints.</summary>
        [TestMethod]
        public void FileMetadata()
        {
            using var f = new TestFile();
            byte enabled = 1, logging = 1, hint = 0;
            Check(H5F.get_mdc_logging_status(f.Id, ref enabled, ref logging));
            Assert.AreEqual((byte)0, enabled);
            Assert.AreEqual((byte)0, logging);
            Check(H5F.set_dset_no_attrs_hint(f.Id, 1));
            Check(H5F.get_dset_no_attrs_hint(f.Id, ref hint));
            Assert.AreEqual((byte)1, hint);
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_dset_no_attrs_hint(list, 1));
            hint = 0;
            Check(H5P.get_dset_no_attrs_hint(list, ref hint));
            Assert.AreEqual((byte)1, hint);
            Assert.IsTrue(H5F.get_free_sections(f.Id, H5F.mem_t.DEFAULT, IntPtr.Zero, null).ToInt64() >= 0);

            long group = f.Own(H5G.create(f.Id, "group"), H5G.close);
            Check(H5O.disable_mdc_flushes(group));
            Check(H5O.enable_mdc_flushes(group));
            Check(H5O.set_comment_by_name(f.Id, "group", "metadata"));
            Check(H5O.flush(group));
            Check(H5G.refresh(group));
            Check(H5O.refresh(group));
            var text = new StringBuilder(32);
            Assert.AreEqual((IntPtr)8, H5O.get_comment_by_name(f.Id, "group", text, (IntPtr)32));
            Assert.AreEqual("metadata", text.ToString());
        }

        /// <summary>Verifies optional filter composition, removal and actual integer round trips.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void NumericFilter(bool nbit)
        {
            using var f = new TestFile();
            long list = f.List(H5P.DATASET_CREATE);
            Check(H5P.set_chunk(list, 1, new ulong[] { 4 }));
            Check(H5P.set_shuffle(list));
            Check(H5P.remove_filter(list, H5Z.filter_t.SHUFFLE));
            Assert.AreEqual(0, H5P.get_nfilters(list));
            if (nbit) Check(H5P.set_nbit(list));
            else Check(H5P.set_scaleoffset(list, H5Z.SO_scale_type_t.INT, 0));
            long d = f.Create(H5T.NATIVE_INT, f.Space(4), list);
            int[] values = [-4, 3, 5, 6];
            fixed (int* p = values)
                Check(H5D.write(d, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            f.Reopen();
            var result = new int[4];
            fixed (int* p = result)
                Check(H5D.read(f.Open(), H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
            CollectionAssert.AreEqual(values, result);
        }
    }
}
