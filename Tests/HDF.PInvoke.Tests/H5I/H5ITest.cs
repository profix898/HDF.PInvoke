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

namespace UnitTests
{
    /// <summary>Exercises the H5I API against the native library.</summary>
    [TestClass]
    [TestCategory("H5I")]
    public class H5ITest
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
        /// Exercises the native <c>H5Idec_ref</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Idec_refTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.dec_ref(gid) >= 0);
            Assert.IsFalse(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.dec_ref(gid) >= 0);
            Assert.IsFalse(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Idec_ref</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Idec_refTest2()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.inc_ref(gid) >= 0);
            Assert.IsTrue(H5I.dec_ref(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.inc_ref(gid) >= 0);
            Assert.IsTrue(H5I.dec_ref(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Idec_ref</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Idec_refTest3()
        {
            Assert.IsFalse(H5I.dec_ref(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iget_file_id</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Iget_file_idTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);

            var file = H5I.get_file_id(gid);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(file == m_v0_test_file);

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);

            file = H5I.get_file_id(gid);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(file == m_v2_test_file);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iget_file_id</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Iget_file_idTest2()
        {
            Assert.IsFalse(
                H5I.get_file_id(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iget_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Iget_nameTest1()
        {
            var gid = H5G.create(m_v0_test_file, "AAAAAAAAAAAAAAAAAAAAA");

            Assert.IsTrue(gid > 0);

            var buf_size = H5I.get_name(gid, (StringBuilder)null,
                IntPtr.Zero) + 1;

            Assert.IsTrue(buf_size.ToInt32() > 1);
            var nameBuilder = new StringBuilder(buf_size.ToInt32());
            var size = H5I.get_name(gid, nameBuilder, buf_size);

            Assert.IsTrue(size.ToInt32() > 0);
            Assert.IsTrue(nameBuilder.ToString() == "/AAAAAAAAAAAAAAAAAAAAA");

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "AAAAAAAAAAAAAAAAAAAAA");

            Assert.IsTrue(gid > 0);

            buf_size = H5I.get_name(gid, (StringBuilder)null, IntPtr.Zero) + 1;

            Assert.IsTrue(buf_size.ToInt32() > 1);
            nameBuilder = new StringBuilder(buf_size.ToInt32());
            size = H5I.get_name(gid, nameBuilder, buf_size);

            Assert.IsTrue(size.ToInt32() > 0);
            Assert.IsTrue(nameBuilder.ToString() == "/AAAAAAAAAAAAAAAAAAAAA");

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iget_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Iget_nameTest2()
        {
            var size = H5I.get_name(Utilities.InvalidId, null,
                IntPtr.Zero);

            Assert.IsFalse(size.ToInt32() >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iget_type</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Iget_typeTest1()
        {
            Assert.IsTrue(H5I.get_type(m_v0_class_file) == H5I.type_t.FILE);
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.get_type(gid) == H5I.type_t.GROUP);
            Assert.IsTrue(H5G.close(gid) >= 0);

            Assert.IsTrue(H5I.get_type(m_v2_class_file) == H5I.type_t.FILE);
            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.get_type(gid) == H5I.type_t.GROUP);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iget_type</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Iget_typeTest2()
        {
            Assert.IsTrue(H5I.get_type(Utilities.InvalidId) ==
                                                                H5I.type_t.BADID);
        }

        /// <summary>
        /// Exercises the native <c>H5Iinc_ref</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Iinc_refTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.inc_ref(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.inc_ref(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iinc_ref</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Iinc_refTest2()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.inc_ref(gid) >= 0);
            Assert.IsTrue(H5I.dec_ref(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.inc_ref(gid) >= 0);
            Assert.IsTrue(H5I.dec_ref(gid) >= 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iinc_ref</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Iinc_refTest3()
        {
            Assert.IsFalse(H5I.inc_ref(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iis_valid</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Iis_validTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.is_valid(gid) > 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
            Assert.IsTrue(H5I.is_valid(gid) == 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid > 0);
            Assert.IsTrue(H5I.is_valid(gid) > 0);
            Assert.IsTrue(H5G.close(gid) >= 0);
            Assert.IsTrue(H5I.is_valid(gid) == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Iis_valid</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Iis_validTest2()
        {
            Assert.IsTrue(H5I.is_valid(Utilities.InvalidId) == 0);
        }
    }
}
