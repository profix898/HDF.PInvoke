/* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
 * Copyright by The HDF Group.                                               *
 * Copyright by the Board of Trustees of the University of Illinois.         *
 * All rights reserved.                                                      *
 *                                                                           *
 * This file is part of HDF.PInvoke. Copyright notices and redistribution
 * terms for the wrapper and its native dependencies are in LICENSE.txt
 * at the repository and package root.
 * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * */

using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    /// <summary>Exercises the H5P API against the native library.</summary>
    [TestClass]
    [TestCategory("H5P")]
    public class H5PTest
    {
        /// <summary>
        /// Creates the native resources shared by this test fixture.
        /// </summary>
        [ClassInitialize]
        public static void ClassInit(TestContext _)
        {
            // Share one file per format across the fixture.
            m_v0_class_file = Utilities.CreateMemoryFile(out m_v0_class_file_name,
                H5F.libver_t.EARLIEST);

            Assert.IsTrue(m_v0_class_file >= 0);
            m_v2_class_file = Utilities.CreateMemoryFile(out m_v2_class_file_name);

            Assert.IsTrue(m_v2_class_file >= 0);

            m_lcpl = H5P.create(H5P.LINK_CREATE);

            Assert.IsTrue(H5P.set_create_intermediate_group(m_lcpl, 1) >= 0);

            m_lcpl_utf8 = H5P.copy(m_lcpl);

            Assert.IsTrue(
                H5P.set_char_encoding(m_lcpl_utf8, H5T.cset_t.UTF8) >= 0);
        }

        /// <summary>
        /// Creates fresh native resources for the current test.
        /// </summary>
        [TestInitialize]
        public void Init()
        {
            Utilities.DisableErrorPrinting();

            // Isolate changes made by each test.
            m_v0_test_file = Utilities.CreateMemoryFile(out m_v0_test_file_name,
                H5F.libver_t.EARLIEST);

            Assert.IsTrue(m_v0_test_file >= 0);

            m_v2_test_file = Utilities.CreateMemoryFile(out m_v2_test_file_name);

            Assert.IsTrue(m_v2_test_file >= 0);
        }

        /// <summary>
        /// Closes and removes the native resources created for the current test.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
            // close the test-local files
            Assert.IsTrue(H5F.close(m_v0_test_file) >= 0);
            Assert.IsTrue(H5F.close(m_v2_test_file) >= 0);
            File.Delete(m_v0_test_file_name);
            File.Delete(m_v2_test_file_name);
        }

        /// <summary>
        /// Closes and removes the native resources shared by this test fixture.
        /// </summary>
        [ClassCleanup]
        public static void ClassCleanup()
        {
            Assert.IsTrue(H5P.close(m_lcpl) >= 0);
            Assert.IsTrue(H5P.close(m_lcpl_utf8) >= 0);

            // close the global test files
            Assert.IsTrue(H5F.close(m_v0_class_file) >= 0);
            Assert.IsTrue(H5F.close(m_v2_class_file) >= 0);
            File.Delete(m_v0_class_file_name);
            File.Delete(m_v2_class_file_name);
        }

        /// <summary>
        /// Retains the fixture's v0 class file identifier.
        /// </summary>
        private static hid_t m_v0_class_file = -1;

        /// <summary>
        /// Retains the fixture's v0 class file name path.
        /// </summary>
        private static string m_v0_class_file_name;

        /// <summary>
        /// Retains the fixture's v2 class file identifier.
        /// </summary>
        private static hid_t m_v2_class_file = -1;

        /// <summary>
        /// Retains the fixture's v2 class file name path.
        /// </summary>
        private static string m_v2_class_file_name;

        /// <summary>
        /// Retains the link-creation property list used for ASCII link names.
        /// </summary>
        private static hid_t m_lcpl;

        /// <summary>
        /// Retains the link-creation property list configured for UTF-8 link names.
        /// </summary>
        private static hid_t m_lcpl_utf8;

        /// <summary>
        /// Retains the fixture's v0 test file identifier.
        /// </summary>
        private hid_t m_v0_test_file = -1;

        /// <summary>
        /// Retains the fixture's v0 test file name path.
        /// </summary>
        private string m_v0_test_file_name;

        /// <summary>
        /// Retains the fixture's v2 test file identifier.
        /// </summary>
        private hid_t m_v2_test_file = -1;

        /// <summary>
        /// Retains the fixture's v2 test file name path.
        /// </summary>
        private string m_v2_test_file_name;

        /// <summary>
        /// Provides multilingual strings that exercise UTF-8 encoding beyond ASCII.
        /// </summary>
        private static string[] m_utf8strings = new string[] { "Ελληνικά", "日本語", "العربية", "экземпляр", "סקרן" };

        /// <summary>
        /// Exercises the native <c>H5Pget_mdc_image_config</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Pget_mdc_image_configTest1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);
            var conf = new H5AC.cache_image_config_t { version = H5AC.CURR_CACHE_IMAGE_CONFIG_VERSION };

            Assert.IsTrue(H5P.get_mdc_image_config(fapl, ref conf) >= 0);
            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pglobals</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5PglobalsTest1()
        {
            hsize_t[] dims = { 10, 10, 10 };
            hsize_t[] max_dims = { H5S.UNLIMITED, H5S.UNLIMITED, H5S.UNLIMITED };
            var space = H5S.create_simple(3, dims, max_dims);

            var lcpl = H5P.create(H5P.LINK_CREATE);

            Assert.IsTrue(H5P.set_create_intermediate_group(lcpl, 1) >= 0);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            hsize_t[] chunk = { 64, 64, 64 };

            Assert.IsTrue(H5P.set_chunk(dcpl, 3, chunk) >= 0);
            Assert.IsTrue(H5P.set_deflate(dcpl, 9) >= 0);

            var dset = H5D.create(m_v0_test_file, "A/B/C", H5T.IEEE_F32BE,
                space, lcpl, dcpl);

            Assert.IsTrue(dset >= 0);

            var plist = H5D.get_create_plist(dset);

            Assert.IsTrue(H5D.layout_t.CHUNKED == H5P.get_layout(plist));
            Assert.IsTrue(H5P.close(plist) >= 0);

            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "A/B/C", H5T.IEEE_F32BE,
                space, lcpl, dcpl);

            Assert.IsTrue(dset >= 0);

            plist = H5D.get_create_plist(dset);

            Assert.IsTrue(H5D.layout_t.CHUNKED == H5P.get_layout(plist));
            Assert.IsTrue(H5P.close(plist) >= 0);

            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5P.close(lcpl) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_evict_on_close</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Pset_evict_on_closeTest1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);
            Assert.IsTrue(H5P.set_evict_on_close(fapl, 1) >= 0);
            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_evict_on_close</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Pset_evict_on_closeTest2()
        {
            var fcpl = H5P.create(H5P.FILE_CREATE);

            Assert.IsTrue(fcpl >= 0);
            Assert.IsFalse(H5P.set_evict_on_close(fcpl, 1) >= 0);
            Assert.IsTrue(H5P.close(fcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_mdc_image_config</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Pset_mdc_image_configTest1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            Assert.IsTrue(H5P.set_libver_bounds(fapl, H5F.libver_t.LATEST, H5F.libver_t.LATEST) >= 0);

            var conf = new H5AC.cache_image_config_t
            {
                version = H5AC.CURR_CACHE_IMAGE_CONFIG_VERSION,
                generate_image = 1,
                save_resize_status = 0,
                entry_ageout = H5AC.CACHE_IMAGE__ENTRY_AGEOUT__NONE
            };

            Assert.IsTrue(H5P.set_mdc_image_config(fapl, ref conf) >= 0);
            var roundTrip = new H5AC.cache_image_config_t { version = H5AC.CURR_CACHE_IMAGE_CONFIG_VERSION };

            Assert.IsTrue(H5P.get_mdc_image_config(fapl, ref roundTrip) >= 0);
            Assert.AreEqual((byte)1, roundTrip.generate_image);
            Assert.AreEqual(H5AC.CACHE_IMAGE__ENTRY_AGEOUT__NONE, roundTrip.entry_ageout);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_userblock</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Pset_userblockTest1()
        {
            var fcpl = H5P.create(H5P.FILE_CREATE);

            Assert.IsTrue(fcpl >= 0);
            Assert.IsTrue(H5P.set_userblock(fcpl, 1024) >= 0);
            Assert.IsTrue(H5P.close(fcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_userblock</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Pset_userblockTest2()
        {
            var fcpl = H5P.create(H5P.FILE_CREATE);

            Assert.IsTrue(fcpl >= 0);
            Assert.IsTrue(H5P.set_userblock(fcpl, 1024) >= 0);

            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_TRUNC, fcpl);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);

            hsize_t size = 0;

            Assert.IsTrue(H5P.get_userblock(fcpl, ref size) >= 0);
            Assert.IsTrue(size == 1024);

            File.Delete(fname);

            Assert.IsTrue(H5P.close(fcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_userblock</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Pset_userblockTest3()
        {
            var fcpl = H5P.create(H5P.FILE_CREATE);

            Assert.IsTrue(fcpl >= 0);
            Assert.IsTrue(H5P.set_userblock(fcpl, 0) >= 0);
            Assert.IsFalse(H5P.set_userblock(fcpl, 111) >= 0);
            Assert.IsTrue(H5P.set_userblock(fcpl, 512) >= 0);
            Assert.IsFalse(H5P.set_userblock(fcpl, 513) >= 0);
            Assert.IsTrue(H5P.close(fcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_virtual_prefix</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Pset_virtual_prefixTest1()
        {
            var dapl = H5P.create(H5P.DATASET_ACCESS);

            Assert.IsTrue(dapl >= 0);
            var prefix = "foo";

            Assert.IsTrue(H5P.set_virtual_prefix(dapl, prefix) >= 0);

            var sb = new StringBuilder(4);
            var size = new IntPtr(4);

            Assert.IsTrue(H5P.get_virtual_prefix(dapl, sb, size).ToInt32() == 3);

            Assert.IsTrue(H5P.close(dapl) >= 0);
        }
    }
}
