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
using System.IO;
using System.Runtime.InteropServices;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hid_t = System.Int64;

namespace UnitTests
{
    /// <summary>Exercises the H5G API against the native library.</summary>
    [TestClass]
    [TestCategory("H5G")]
    public class H5GTest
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
        /// Exercises the native <c>H5Gclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5GcloseTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5GcloseTest2()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) < 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gclose</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5GcloseTest3()
        {
            var gid = Utilities.InvalidId;

            Assert.IsTrue(H5G.close(gid) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gcreate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5GcreateTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);

            var gid1 = H5G.create(gid, "B");

            Assert.IsTrue(gid1 > 0);

            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);

            gid1 = H5G.create(gid, "B");

            Assert.IsTrue(gid1 > 0);

            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gcreate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5GcreateTest2()
        {
            var file = Utilities.InvalidId;
            var gid = H5G.create(file, "A");

            Assert.IsTrue(gid < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gcreate</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5GcreateTest3()
        {
            var lcpl = H5P.create(H5P.LINK_CREATE);

            Assert.IsTrue(lcpl >= 0);
            Assert.IsTrue(H5P.set_create_intermediate_group(lcpl, 1) >= 0);
            var gid = H5G.create(m_v0_test_file, "A/B/C/D/E/F/G/H", lcpl);

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
            var gid1 = H5G.create(m_v2_test_file, "A/B/C/D/E/F/G/H", lcpl);

            Assert.IsTrue(gid1 > 0);
            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5P.close(lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gcreate_anon</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Gcreate_anonTest1()
        {
            var gid = H5G.create_anon(m_v0_test_file);

            Assert.IsTrue(gid > 0);

            var gid1 = H5G.create_anon(gid);

            Assert.IsTrue(gid1 > 0);

            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create_anon(m_v2_test_file);

            Assert.IsTrue(gid > 0);

            gid1 = H5G.create_anon(gid);

            Assert.IsTrue(gid1 > 0);

            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gcreate_anon</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Gcreate_anonTest2()
        {
            var file = Utilities.InvalidId;
            var gid = H5G.create_anon(file);

            Assert.IsTrue(gid < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_create_plist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Gget_create_plistTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);

            var gcpl = H5G.get_create_plist(gid);

            Assert.IsTrue(gcpl > 0);

            var gid1 = H5G.create_anon(gid);

            Assert.IsTrue(gid1 > 0);

            var gcpl1 = H5G.get_create_plist(gid1);

            Assert.IsTrue(gcpl1 > 0);

            Assert.IsTrue(H5P.close(gcpl1) >= 0);
            Assert.IsTrue(H5P.close(gcpl) >= 0);
            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);

            gcpl = H5G.get_create_plist(gid);

            Assert.IsTrue(gcpl > 0);

            gid1 = H5G.create_anon(gid);

            Assert.IsTrue(gid1 > 0);

            gcpl1 = H5G.get_create_plist(gid1);

            Assert.IsTrue(gcpl1 > 0);

            Assert.IsTrue(H5P.close(gcpl1) >= 0);
            Assert.IsTrue(H5P.close(gcpl) >= 0);
            Assert.IsTrue(H5G.close(gid1) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_create_plist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Gget_create_plistTest2()
        {
            var group = Utilities.InvalidId;
            var gcpl = H5G.get_create_plist(group);

            Assert.IsTrue(gcpl < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Gget_infoTest1()
        {
            var info = new H5G.info_t();

            Assert.IsTrue(H5G.get_info(m_v0_class_file, ref info) >= 0);
            Assert.IsTrue(H5G.get_info(m_v0_test_file, ref info) >= 0);
            Assert.IsTrue(H5G.get_info(m_v2_class_file, ref info) >= 0);
            Assert.IsTrue(H5G.get_info(m_v2_test_file, ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_info</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Gget_infoTest2()
        {
            var info = new H5G.info_t();
            var gid = Utilities.InvalidId;

            Assert.IsTrue(H5G.get_info(gid, ref info) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_info_by_index</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Gget_info_by_indexTest1()
        {
            var group = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(group >= 0);
            var info = new H5G.info_t();

            Assert.IsTrue(H5G.get_info_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 0,
                ref info) >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);

            group = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(H5G.get_info_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 0,
                ref info) >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_info_by_index</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Gget_info_by_indexTest2()
        {
            var info = new H5G.info_t();

            Assert.IsTrue(H5G.get_info_by_idx(m_v0_test_file, ".",
                H5.index_t.CRT_ORDER, H5.iter_order_t.NATIVE, 0,
                ref info) < 0);
            Assert.IsTrue(H5G.get_info_by_idx(m_v2_test_file, ".",
                H5.index_t.CRT_ORDER, H5.iter_order_t.NATIVE, 0,
                ref info) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_info_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Gget_info_by_nameTest1()
        {
            var info = new H5G.info_t();

            Assert.IsTrue(
                H5G.get_info_by_name(m_v0_class_file, ".", ref info) >= 0);
            Assert.IsTrue(
                H5G.get_info_by_name(m_v0_test_file, ".", ref info) >= 0);
            Assert.IsTrue(
                H5G.get_info_by_name(m_v2_class_file, ".", ref info) >= 0);
            Assert.IsTrue(
                H5G.get_info_by_name(m_v2_test_file, ".", ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gget_info_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Gget_info_by_nameTest2()
        {
            var group = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(group >= 0);
            var info = new H5G.info_t();

            Assert.IsTrue(
                H5G.get_info_by_name(m_v0_test_file, "A", ref info) >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);

            group = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(
                H5G.get_info_by_name(m_v2_test_file, "A", ref info) >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gopen</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5GopenTest1()
        {
            var group = H5G.open(m_v0_class_file, ".");

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);

            group = H5G.open(m_v2_class_file, ".");

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Gopen</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5GopenTest2()
        {
            var group = H5G.open(Utilities.InvalidId, ".");

            Assert.IsTrue(group < 0);

            group = H5G.open(Utilities.InvalidId, "A");

            Assert.IsTrue(group < 0);
        }
    }
}
