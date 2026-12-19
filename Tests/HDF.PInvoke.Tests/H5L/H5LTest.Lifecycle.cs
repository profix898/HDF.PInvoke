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
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    public partial class H5LTest
    {
        /// <summary>
        /// Exercises the native <c>H5Lcopy</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5LcopyTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(H5L.copy(m_v0_test_file, "A", gid, "A_copy") >= 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A/B/C/A_copy/B") > 0);

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(H5L.copy(m_v2_test_file, "A", gid, "A_copy") >= 0);
            Assert.IsTrue(H5L.exists(m_v2_test_file, "A/B/C/A_copy/B") > 0);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lcopy</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5LcopyTest2()
        {
            Assert.IsTrue(H5L.create_soft("/my/fantastic/path",
                m_v0_test_file, "A") >= 0);

            // copy symlink to the other test file

            Assert.IsTrue(H5L.copy(m_v0_test_file, "A", m_v2_test_file,
                "C/B/A_copy", m_lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lcopy</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5LcopyTest3()
        {
            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(
                    H5L.copy(m_v0_test_file, Encoding.ASCII.GetBytes("A" + "\0"), gid,
                            Encoding.UTF8.GetBytes(m_utf8strings[i] + "\0"),
                            m_lcpl_utf8) >= 0);

                var path = "A/B/C/" + m_utf8strings[i] + "/B";

                Assert.IsTrue(
                    H5L.exists(m_v0_test_file, Encoding.UTF8.GetBytes(path + "\0")) > 0);
            }

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(
                    H5L.copy(m_v2_test_file, Encoding.ASCII.GetBytes("A" + "\0"), gid,
                            Encoding.UTF8.GetBytes(m_utf8strings[i] + "\0"),
                            m_lcpl_utf8) >= 0);

                var path = "A/B/C/" + m_utf8strings[i] + "/B";

                Assert.IsTrue(
                    H5L.exists(m_v2_test_file, Encoding.UTF8.GetBytes(path + "\0")) > 0);
            }

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lcreate_external</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lcreate_externalTest1()
        {
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                            "A/B/C", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "A/B/C", m_lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lcreate_hard</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lcreate_hardTest1()
        {
            Assert.IsTrue(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file, "A/B/C/D", m_v0_test_file,
                "shortcut") >= 0);

            Assert.IsTrue(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v2_test_file, "A/B/C/D", m_v2_test_file,
                "shortcut") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lcreate_hard</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Lcreate_hardTest2()
        {
            Assert.IsTrue(
                H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl_utf8) >= 0);

            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(
                    H5L.create_hard(m_v0_test_file,
                            Encoding.ASCII.GetBytes("A/B/C/D" + "\0"), m_v0_test_file,
                            Encoding.UTF8.GetBytes(m_utf8strings[i] + "\0")) >= 0);
            }

            Assert.IsTrue(
                H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl_utf8) >= 0);

            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(
                    H5L.create_hard(m_v2_test_file,
                            Encoding.ASCII.GetBytes("A/B/C/D" + "\0"), m_v2_test_file,
                            Encoding.UTF8.GetBytes(m_utf8strings[i] + "\0")) >= 0);
            }
        }

        /// <summary>
        /// Exercises the native <c>H5Lcreate_soft</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lcreate_softTest1()
        {
            Assert.IsTrue(H5L.create_soft("/A/B/C/D", m_v0_test_file,
                "this/is/a/soft/link", m_lcpl) >= 0);

            Assert.IsTrue(H5L.create_soft("/A/B/C/D", m_v2_test_file,
                "this/is/a/soft/link", m_lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lcreate_soft</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Lcreate_softTest2()
        {
            var sym_path = String.Join("/", m_utf8strings);

            Assert.IsTrue(
                H5L.create_soft(Encoding.ASCII.GetBytes("/A/B/C/D" + "\0"),
                m_v0_test_file, Encoding.UTF8.GetBytes(sym_path + "\0"),
                m_lcpl_utf8) >= 0);

            Assert.IsTrue(
                H5L.create_soft(Encoding.ASCII.GetBytes("/A/B/C/D" + "\0"),
                m_v2_test_file, Encoding.UTF8.GetBytes(sym_path + "\0"),
                m_lcpl_utf8) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ldelete</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5LdeleteTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file,
                Encoding.ASCII.GetBytes("A/B/C/D" + "\0"), m_v0_test_file,
                Encoding.ASCII.GetBytes("shortcut" + "\0")) >= 0);

            var group = H5G.open(m_v0_test_file, "A/B/C");

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(H5L.delete(group, "D") >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);

            Assert.IsTrue(H5L.exists(m_v0_test_file, "shortcut") > 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A/B/C/D") == 0);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v2_test_file,
                Encoding.ASCII.GetBytes("A/B/C/D" + "\0"), m_v2_test_file,
                Encoding.ASCII.GetBytes("shortcut" + "\0")) >= 0);

            group = H5G.open(m_v2_test_file, "A/B/C");

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(H5L.delete(group, "D") >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);

            Assert.IsTrue(H5L.exists(m_v0_test_file, "shortcut") > 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A/B/C/D") == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ldelete_by_index</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Ldelete_by_indexTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D0", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D1", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D2", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file,
                Encoding.ASCII.GetBytes("A/B/C/D1" + "\0"), m_v0_test_file,
                Encoding.ASCII.GetBytes("shortcut" + "\0")) >= 0);

            Assert.IsTrue(H5L.delete_by_idx(m_v0_test_file, "A/B/C",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1) >= 0);

            Assert.IsTrue(H5L.exists(m_v0_test_file, "shortcut") > 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A/B/C/D1") == 0);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D0", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D1", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D2", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v2_test_file,
                Encoding.ASCII.GetBytes("A/B/C/D1" + "\0"), m_v2_test_file,
                Encoding.ASCII.GetBytes("shortcut" + "\0")) >= 0);

            Assert.IsTrue(H5L.delete_by_idx(m_v2_test_file, "A/B/C",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1) >= 0);

            Assert.IsTrue(H5L.exists(m_v2_test_file, "shortcut") > 0);
            Assert.IsTrue(H5L.exists(m_v2_test_file, "A/B/C/D1") == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lexists</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5LexistsTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A") > 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A/B") > 0);
            Assert.IsTrue(H5L.exists(m_v0_test_file, "A/C/B") < 0);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(H5L.exists(m_v2_test_file, "A") > 0);
            Assert.IsTrue(H5L.exists(m_v2_test_file, "A/B") > 0);
            Assert.IsTrue(H5L.exists(m_v2_test_file, "A/C/B") < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lexists</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5LexistsTest2()
        {
            Assert.IsTrue(H5L.exists(m_v0_test_file, ".") == 0);
            Assert.IsTrue(H5L.exists(m_v2_test_file, ".") == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lexists</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5LexistsTest3()
        {
            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                var size = Encoding.UTF8.GetBytes(m_utf8strings[i]).Length;
                var buf = new byte[size + 1];
                Array.Copy(Encoding.UTF8.GetBytes(m_utf8strings[i]), buf, size);

                Assert.IsTrue(
                    H5G.close(H5G.create(m_v0_test_file, buf, m_lcpl_utf8))
                    >= 0);
                Assert.IsTrue(H5L.exists(m_v0_test_file, buf) > 0);

                Assert.IsTrue(
                    H5G.close(H5G.create(m_v2_test_file, buf, m_lcpl_utf8))
                    >= 0);
                Assert.IsTrue(H5L.exists(m_v2_test_file, buf) > 0);
            }
        }

        /// <summary>
        /// Exercises the native <c>H5Lmove</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5LmoveTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file, "A/B/C/D", m_v0_test_file,
                "shortcut") >= 0);
            Assert.IsTrue(
                H5L.move(m_v0_test_file, "shortcut", m_v0_test_file,
                "A/B/C/D/E") >= 0);
            Assert.IsTrue(
                H5L.exists(m_v0_test_file, "A/B/C/D/E") > 0);
            Assert.IsTrue(
                H5L.exists(m_v0_test_file, "A/B/C/D/shortcut") == 0);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v2_test_file, "A/B/C/D", m_v2_test_file,
                "shortcut") >= 0);
            Assert.IsTrue(
                H5L.move(m_v2_test_file, "shortcut", m_v2_test_file,
                "A/B/C/D/E") >= 0);
            Assert.IsTrue(
                H5L.exists(m_v0_test_file, "A/B/C/D/E") > 0);
            Assert.IsTrue(
                H5L.exists(m_v0_test_file, "A/B/C/D/shortcut") == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lmove</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5LmoveTest2()
        {
            var size = Encoding.UTF8.GetBytes(m_utf8strings[0]).Length;
            var target = new byte[size + 1];
            Array.Copy(Encoding.UTF8.GetBytes(m_utf8strings[0]), target, size);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file, "A/B/C/D", m_v0_test_file,
                "shortcut") >= 0);
            Assert.IsTrue(
                H5L.move(m_v0_test_file,
                Encoding.ASCII.GetBytes("shortcut\0"), m_v0_test_file,
                target, m_lcpl_utf8) >= 0);

            Assert.IsTrue(H5L.exists(m_v0_test_file, target) > 0);
        }
    }
}
