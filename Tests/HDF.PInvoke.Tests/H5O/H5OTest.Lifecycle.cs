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
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5OTest
    {
        /// <summary>
        /// Exercises the native <c>H5Oclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5OcloseTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5O.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5O.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5OcloseTest2()
        {
            var gid = H5G.create(m_v0_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5O.close(gid) >= 0);
            Assert.IsTrue(H5O.close(gid) < 0);

            gid = H5G.create(m_v2_test_file, "A");

            Assert.IsTrue(gid >= 0);
            Assert.IsTrue(H5O.close(gid) >= 0);
            Assert.IsTrue(H5O.close(gid) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oclose</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5OcloseTest3()
        {
            var gid = Utilities.InvalidId;

            Assert.IsTrue(H5O.close(gid) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oclose</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5OcloseTest4()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5O.close(space) < 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ocopy</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5OcopyTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(
                H5O.copy(m_v0_test_file, "A", m_v2_test_file, "A_copy") >= 0);

            Assert.IsTrue(H5L.exists(m_v2_test_file, "A_copy/B/C") > 0);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ocopy</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5OcopyTest2()
        {
            Assert.IsTrue(H5L.create_soft("/my/fantastic/path",
                m_v0_test_file, "A") >= 0);

            Assert.IsTrue(H5O.copy(m_v0_test_file, ".", m_v2_test_file,
                "C/B/A_copy", H5P.DEFAULT, m_lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Odecr_refcount</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Odecr_refcountTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            // Don't try this at home!
            Assert.IsTrue(H5O.decr_refcount(gid) >= 0);

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            // Don't try this at home!
            Assert.IsTrue(H5O.decr_refcount(gid) >= 0);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Odecr_refcount</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Odecr_refcountTest2()
        {
            Assert.IsFalse(
                H5O.decr_refcount(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oexists_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Oexists_by_nameTest1()
        {
            Assert.IsTrue(H5L.create_soft("/oh my",
                m_v0_test_file, "AA") >= 0);

            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(H5O.exists_by_name(m_v0_test_file, "A/B") > 0);

            Assert.IsTrue(H5O.exists_by_name(m_v0_test_file, "AA") == 0);

            Assert.IsTrue(
                H5O.exists_by_name(m_v0_test_file, "A/B/Caesar") == 0);

            Assert.IsTrue(H5G.close(gid) >= 0);

            Assert.IsTrue(H5L.create_soft("/oh my",
                m_v2_test_file, "AA") >= 0);

            gid = H5G.create(m_v2_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(H5O.exists_by_name(m_v2_test_file, "A/B") > 0);

            Assert.IsTrue(H5O.exists_by_name(m_v2_test_file, "AA") == 0);

            Assert.IsTrue(
                H5O.exists_by_name(m_v2_test_file, "A/B/Caesar") == 0);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oexists_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Oexists_by_nameTest2()
        {
            Assert.IsFalse(
                H5O.exists_by_name(Utilities.InvalidId,
                            (string)null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oincr_refcount</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Oincr_refcountTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            // Don't try this at home!
            Assert.IsTrue(H5O.incr_refcount(gid) >= 0);

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            // Don't try this at home!
            Assert.IsTrue(H5O.incr_refcount(gid) >= 0);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oincr_refcount</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Oincr_refcountTest2()
        {
            Assert.IsFalse(
                H5O.incr_refcount(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Olink</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5OlinkTest1()
        {
            var gid = H5G.create_anon(m_v0_test_file);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(H5O.link(gid, m_v0_test_file, "A/B/C", m_lcpl) >= 0);

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create_anon(m_v2_test_file);

            Assert.IsTrue(gid >= 0);

            Assert.IsTrue(H5O.link(gid, m_v2_test_file, "A/B/C", m_lcpl) >= 0);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Olink</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5OlinkTest2()
        {
            Assert.IsFalse(
                H5O.link(Utilities.InvalidId, m_v0_test_file,
                            "A/B/C", m_lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oopen</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5OopenTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C", m_lcpl)) >= 0);
            var obj = H5O.open(m_v0_test_file, "A/B");

            Assert.IsTrue(obj >= 0);
            Assert.IsTrue(H5O.close(obj) >= 0);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C", m_lcpl)) >= 0);
            obj = H5O.open(m_v2_test_file, "A/B");

            Assert.IsTrue(obj >= 0);
            Assert.IsTrue(H5O.close(obj) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oopen</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5OopenTest2()
        {
            Assert.IsFalse(
                H5O.open(Utilities.InvalidId, ".") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oopen_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Oopen_by_idxTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "AA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "AAA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "AAAA")) >= 0);

            var obj = H5O.open_by_idx(m_v0_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0);

            Assert.IsTrue(obj >= 0);
            Assert.IsTrue(H5O.close(obj) >= 0);

            obj = H5O.open_by_idx(m_v0_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 2);

            Assert.IsTrue(obj >= 0);
            Assert.IsTrue(H5O.close(obj) >= 0);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "AA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "AAA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "AAAA")) >= 0);

            obj = H5O.open_by_idx(m_v2_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0);

            Assert.IsTrue(obj >= 0);
            Assert.IsTrue(H5O.close(obj) >= 0);

            obj = H5O.open_by_idx(m_v2_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 2);

            Assert.IsTrue(obj >= 0);
            Assert.IsTrue(H5O.close(obj) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oopen_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Oopen_by_idxTest2()
        {
            Assert.IsFalse(
                H5O.open_by_idx(Utilities.InvalidId, ".",
                            H5.index_t.NAME, H5.iter_order_t.NATIVE,
                            44) >= 0);
            Assert.IsFalse(
                H5O.open_by_idx(m_v2_class_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE,
                hsize_t.MaxValue) >= 0);
        }
    }
}
