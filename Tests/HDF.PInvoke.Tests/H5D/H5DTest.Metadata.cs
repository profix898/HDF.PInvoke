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
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5DTest
    {
        /// <summary>
        /// Exercises the native <c>H5Dget_access_plist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_access_plistTest1()
        {
            var dset = H5D.create(m_v0_test_file, "dset", H5T.IEEE_F64BE,
                m_space_null);

            Assert.IsTrue(dset >= 0);

            var dapl = H5D.get_access_plist(dset);

            Assert.IsTrue(dapl >= 0);

            Assert.IsTrue(H5P.close(dapl) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_access_plist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_access_plistTest2()
        {
            Assert.IsFalse(
                H5D.get_access_plist(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_offset</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_offsetTest1()
        {
            var dset = H5D.create(m_v0_test_file, "dset", H5T.IEEE_F64BE,
                m_space_null);

            Assert.IsTrue(dset >= 0);

            Assert.IsTrue(H5D.get_offset(dset) > 0);

            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.IEEE_F64BE,
                m_space_null);

            Assert.IsTrue(dset >= 0);

            Assert.IsTrue(H5D.get_offset(dset) > 0);

            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_offset</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_offsetTest2()
        {
            Assert.IsTrue(
                H5D.get_offset(Utilities.InvalidId)
                                                                == H5.HADDR_UNDEF);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_space</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_spaceTest1()
        {
            hsize_t[] dims = { 1024, 2048 };
            var space = H5S.create_simple(dims.Length, dims, null);

            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            var space1 = H5D.get_space(dset);

            Assert.IsTrue(space1 >= 0);
            Assert.IsTrue(H5S.extent_equal(space, space1) > 0);
            Assert.IsTrue(H5S.close(space1) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            space1 = H5D.get_space(dset);

            Assert.IsTrue(space1 >= 0);
            Assert.IsTrue(H5S.extent_equal(space, space1) > 0);
            Assert.IsTrue(H5S.close(space1) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_space</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_spaceTest2()
        {
            Assert.IsFalse(H5D.get_space(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_space_status</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_space_statusTest1()
        {
            hsize_t[] dims = { 1024, 2048 };
            var space = H5S.create_simple(dims.Length, dims, null);

            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            var status = H5D.space_status_t.ERROR;

            Assert.IsTrue(H5D.get_space_status(dset, ref status) >= 0);
            Assert.IsTrue(status == H5D.space_status_t.NOT_ALLOCATED);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            status = H5D.space_status_t.ERROR;

            Assert.IsTrue(H5D.get_space_status(dset, ref status) >= 0);
            Assert.IsTrue(status == H5D.space_status_t.NOT_ALLOCATED);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_space_status</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_space_statusTest2()
        {
            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                m_space_null);

            Assert.IsTrue(dset >= 0);
            var status = H5D.space_status_t.ERROR;

            Assert.IsTrue(H5D.get_space_status(dset, ref status) >= 0);
            Assert.IsTrue(status == H5D.space_status_t.NOT_ALLOCATED);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE,
                m_space_null);

            Assert.IsTrue(dset >= 0);
            status = H5D.space_status_t.ERROR;

            Assert.IsTrue(H5D.get_space_status(dset, ref status) >= 0);
            Assert.IsTrue(status == H5D.space_status_t.NOT_ALLOCATED);
            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_space_status</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Dget_space_statusTest3()
        {
            var status = H5D.space_status_t.ERROR;

            Assert.IsFalse(H5D.get_space_status(Utilities.InvalidId,
                ref status) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_storage_size</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_storage_sizeTest1()
        {
            hsize_t[] dims = { 1024, 2048 };
            var space = H5S.create_simple(2, dims, null);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            Assert.IsTrue(
                H5P.set_alloc_time(dcpl, H5D.alloc_time_t.EARLY) >= 0);

            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                space, H5P.DEFAULT, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.get_storage_size(dset) == 4194304);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE,
                space, H5P.DEFAULT, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.get_storage_size(dset) == 4194304);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_storage_size</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_storage_sizeTest2()
        {
            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                m_space_null);

            Assert.IsTrue(dset >= 0);
            var size = H5D.get_storage_size(dset);

            Assert.IsTrue(H5D.get_storage_size(dset) == 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE,
                m_space_null);

            Assert.IsTrue(dset >= 0);
            size = H5D.get_storage_size(dset);

            Assert.IsTrue(H5D.get_storage_size(dset) == 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_storage_size</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Dget_storage_sizeTest3()
        {
            Assert.IsFalse(
                H5D.get_storage_size(Utilities.InvalidId) > 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_type</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_typeTest1()
        {
            hsize_t[] dims = { 1024, 2048 };
            var space = H5S.create_simple(dims.Length, dims, null);

            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            var type = H5D.get_type(dset);

            Assert.IsTrue(type >= 0);
            Assert.IsTrue(H5T.equal(type, H5T.STD_I16LE) > 0);
            Assert.IsTrue(H5T.close(type) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            type = H5D.get_type(dset);

            Assert.IsTrue(type >= 0);
            Assert.IsTrue(H5T.equal(type, H5T.STD_I16LE) > 0);
            Assert.IsTrue(H5T.close(type) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_type</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_typeTest2()
        {
            Assert.IsFalse(H5D.get_type(Utilities.InvalidId) >= 0);
        }
    }
}
