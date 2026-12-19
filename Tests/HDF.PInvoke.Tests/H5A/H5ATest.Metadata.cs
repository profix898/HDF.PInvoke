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
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    public partial class H5ATest
    {
        /// <summary>
        /// Exercises the native <c>H5Aget_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_infoTest1()
        {
            var info = new H5A.info_t();
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.get_info(att, ref info) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.get_info(att, ref info) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_info</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_infoTest2()
        {
            var info = new H5A.info_t();

            Assert.IsFalse(
                H5A.get_info(Utilities.InvalidId, ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_info_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_info_by_idxTest1()
        {
            var info = new H5A.info_t();
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            att = H5A.create(m_v2_test_file, "B", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            Assert.IsTrue(H5A.get_info_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 0,
                ref info) >= 0);
            Assert.IsTrue(H5A.get_info_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1,
                ref info) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            Assert.IsTrue(H5A.get_info_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 0,
                ref info) >= 0);

            Assert.IsFalse(H5A.get_info_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1,
                ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_info_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_info_by_idxTest2()
        {
            var info = new H5A.info_t();

            Assert.IsFalse(
                H5A.get_info_by_idx(Utilities.InvalidId, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1024,
                ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_info_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_info_by_nameTest1()
        {
            var info = new H5A.info_t();
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            att = H5A.create(m_v2_test_file, "B", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            Assert.IsTrue(H5A.get_info_by_name(m_v2_test_file, ".", "A",
                ref info) >= 0);
            Assert.IsTrue(H5A.get_info_by_name(m_v2_test_file, ".", "B",
                ref info) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            Assert.IsTrue(H5A.get_info_by_name(m_v0_test_file, ".", "A",
                ref info) >= 0);

            Assert.IsFalse(H5A.get_info_by_name(m_v0_test_file, ".", "B",
                ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_info_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_info_by_nameTest2()
        {
            var info = new H5A.info_t();

            Assert.IsFalse(
                H5A.get_info_by_name(Utilities.InvalidId, ".", ".",
                ref info) >= 0);
            Assert.IsFalse(
                H5A.get_info_by_name(Utilities.InvalidId, ".", "",
                ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_space</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_spaceTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            var space = H5A.get_space(att);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            space = H5A.get_space(att);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_space</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_spaceTest2()
        {
            Assert.IsFalse(
                H5A.get_space(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_storage_size</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_storage_sizeTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            var size = H5A.get_storage_size(att);

            Assert.IsTrue(size == 8);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            size = H5A.get_storage_size(att);

            Assert.IsTrue(size == 8);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_storage_size</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_storage_sizeTest2()
        {
            Assert.IsFalse(
                H5A.get_storage_size(Utilities.InvalidId) > 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_type</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_typeTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            var type = H5A.get_type(att);

            Assert.IsTrue(type >= 0);
            Assert.IsTrue(H5T.equal(type, H5T.IEEE_F64LE) > 0);
            Assert.IsTrue(H5T.close(type) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            type = H5A.get_type(att);

            Assert.IsTrue(type >= 0);
            Assert.IsTrue(H5T.equal(type, H5T.IEEE_F64LE) > 0);
            Assert.IsTrue(H5T.close(type) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_type</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_typeTest2()
        {
            Assert.IsFalse(
                H5A.get_type(Utilities.InvalidId) >= 0);
        }
    }
}
