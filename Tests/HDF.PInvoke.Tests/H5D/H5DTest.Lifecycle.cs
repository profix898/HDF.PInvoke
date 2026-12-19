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
        /// Exercises the native <c>H5Dclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DcloseTest1()
        {
            var dset = H5D.create_anon(m_v0_test_file, H5T.STD_I16LE,
                m_space_null);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create_anon(m_v2_test_file, H5T.STD_I16LE, m_space_null);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5DcloseTest2()
        {
            Assert.IsFalse(H5D.close(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dcreate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DcreateTest1()
        {
            hsize_t[] dims = { 1024, 2048 };
            var space = H5S.create_simple(dims.Length, dims, null);

            var dset = H5D.create(m_v0_test_file, "dset", H5T.STD_I16LE,
                space);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
            dset = H5D.create(m_v2_test_file, "dset", H5T.STD_I16LE, space);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dcreate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5DcreateTest2()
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
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "A/B/C", H5T.IEEE_F32BE,
                space, lcpl, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5P.close(lcpl) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dcreate_anon</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dcreate_anonTest1()
        {
            hsize_t[] dims = { 1024, 2048 };
            var space = H5S.create_simple(dims.Length, dims, null);

            var dset = H5D.create_anon(m_v0_test_file, H5T.STD_I16LE, space);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
            dset = H5D.create_anon(m_v2_test_file, H5T.STD_I16LE, space);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dcreate_anon</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dcreate_anonTest2()
        {
            hsize_t[] dims = { 10, 10, 10 };
            hsize_t[] max_dims = { H5S.UNLIMITED, H5S.UNLIMITED, H5S.UNLIMITED };
            var space = H5S.create_simple(3, dims, max_dims);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            hsize_t[] chunk = { 64, 64, 64 };

            Assert.IsTrue(H5P.set_chunk(dcpl, 3, chunk) >= 0);
            Assert.IsTrue(H5P.set_deflate(dcpl, 9) >= 0);

            var dset = H5D.create_anon(m_v0_test_file, H5T.IEEE_F32BE,
                space, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create_anon(m_v2_test_file, H5T.IEEE_F32BE,
                space, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_create_plist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dget_create_plistTest1()
        {
            var dset = H5D.create(m_v0_test_file, "dset", H5T.IEEE_F64BE,
                m_space_null);

            Assert.IsTrue(dset >= 0);

            var dapl = H5D.get_create_plist(dset);

            Assert.IsTrue(dapl >= 0);

            Assert.IsTrue(H5P.close(dapl) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create(m_v2_test_file, "dset", H5T.IEEE_F64BE,
                m_space_null);

            Assert.IsTrue(dset >= 0);

            dapl = H5D.get_create_plist(dset);

            Assert.IsTrue(dapl >= 0);

            Assert.IsTrue(H5P.close(dapl) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dget_create_plist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dget_create_plistTest2()
        {
            Assert.IsFalse(
                H5D.get_create_plist(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dopen</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DopenTest1()
        {
            Assert.IsTrue(
                H5D.close(H5D.create(m_v0_test_file, "dset", H5T.IEEE_F64BE,
                            m_space_null)) >= 0);
            var dset = H5D.open(m_v0_test_file, "dset");

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(
                H5D.close(H5D.create(m_v2_test_file, "dset", H5T.IEEE_F64BE,
                m_space_null)) >= 0);
            dset = H5D.open(m_v0_test_file, "dset");

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dopen</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5DopenTest2()
        {
            Assert.IsFalse(
                H5D.open(Utilities.InvalidId, "dset") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dset_extent</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dset_extentTest1()
        {
            hsize_t[] dims = { 10, 10, 10 };
            hsize_t[] max_dims = { H5S.UNLIMITED, H5S.UNLIMITED, H5S.UNLIMITED };
            hsize_t[] new_dims = { 10, 20, 30 };
            var space = H5S.create_simple(3, dims, max_dims);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            hsize_t[] chunk = { 64, 64, 64 };

            Assert.IsTrue(H5P.set_chunk(dcpl, 3, chunk) >= 0);

            var dset = H5D.create_anon(m_v0_test_file, H5T.IEEE_F32BE,
                space, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.set_extent(dset, new_dims) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create_anon(m_v2_test_file, H5T.IEEE_F32BE,
                space, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5D.set_extent(dset, new_dims) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dset_extent</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Dset_extentTest2()
        {
            hsize_t[] dims = { 10, 10, 10 };
            hsize_t[] max_dims = { H5S.UNLIMITED, H5S.UNLIMITED, H5S.UNLIMITED };
            var space = H5S.create_simple(3, dims, max_dims);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            hsize_t[] chunk = { 64, 64, 64 };

            Assert.IsTrue(H5P.set_chunk(dcpl, 3, chunk) >= 0);

            var dset = H5D.create_anon(m_v0_test_file, H5T.IEEE_F32BE,
                space, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.ThrowsExactly<System.ArgumentException>(() => H5D.set_extent(dset, System.Array.Empty<ulong>()));
            Assert.IsFalse(H5D.set_extent(dset, (ulong[])null) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            dset = H5D.create_anon(m_v2_test_file, H5T.IEEE_F32BE,
                space, dcpl);

            Assert.IsTrue(dset >= 0);
            Assert.IsFalse(H5D.set_extent(dset, (ulong[])null) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }
    }
}
