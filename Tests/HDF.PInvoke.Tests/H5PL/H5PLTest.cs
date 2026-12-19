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
using uint32_t = System.UInt32;

namespace UnitTests
{
    /// <summary>Exercises the H5PL API against the native library.</summary>
    [TestClass]
    [TestCategory("H5PL")]
    public class H5PLTest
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
        /// Exercises the native <c>H5PLappend</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5PLappendTest1()
        {
            Assert.IsTrue(H5PL.append("foo") >= 0);
            uint32_t listsize = 0;

            Assert.IsTrue(H5PL.size(ref listsize) >= 0);
            Assert.IsTrue(listsize >= 1);
            Assert.IsTrue(H5PL.remove(listsize - 1) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5PLget</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5PLgetTest1()
        {
            uint32_t listsize = 0;

            Assert.IsTrue(H5PL.size(ref listsize) >= 0);
            var sb = new StringBuilder();
            var size = new IntPtr(4);

            Assert.IsTrue(H5PL.append("foo") >= 0);

            try
            {
                Assert.AreEqual(3L, H5PL.get(listsize, sb, size).ToInt64());
                Assert.AreEqual("foo", sb.ToString());
            }
            finally
            {
                H5PL.remove(listsize);
            }
        }

        /// <summary>
        /// Exercises the native <c>H5PLget</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5PLgetTest2()
        {
            uint32_t listsize = 0;

            Assert.IsTrue(H5PL.size(ref listsize) >= 0);
            var sb = new StringBuilder();
            var size = new IntPtr(4);

            Assert.IsTrue(H5PL.get(listsize, sb, size).ToInt64() < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5PLsize</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5PLsizeTest1()
        {
            uint32_t listsize = 0;

            Assert.IsTrue(H5PL.size(ref listsize) >= 0);
            Assert.IsTrue(listsize >= 0);
        }
    }
}
