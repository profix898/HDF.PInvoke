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
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hbool_t = System.Byte;
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5SWMRTest
    {
        /// <summary>
        /// Exercises the native <c>H5Pget_chunk_opts</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Pget_chunk_optsTestSWMR1()
        {
            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);

            // without chunking, H5Pset_chunk_opts will throw an error
            hsize_t[] dims = { 4711 };

            Assert.IsTrue(H5P.set_chunk(dcpl, 1, dims) >= 0);

            var opts = H5D.DONT_FILTER_PARTIAL_CHUNKS;

            Assert.IsTrue(H5P.set_chunk_opts(dcpl, opts) >= 0);

            opts = 4711;

            Assert.IsTrue(H5P.get_chunk_opts(dcpl, ref opts) >= 0);

            Assert.IsTrue(opts == H5D.DONT_FILTER_PARTIAL_CHUNKS);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_log_options</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_log_optionsTestSWMR1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            hbool_t is_enabled = 1;
            var location = "mdc.log";
            hbool_t start_on_access = 0;

            Assert.IsTrue(
                H5P.set_mdc_log_options(fapl, is_enabled, location,
                start_on_access) >= 0);

            var query = new IntPtr(-1);
            Assert.IsTrue(H5P.get_mdc_log_options(fapl, ref is_enabled, null, ref query, ref start_on_access) >= 0);
            Assert.IsTrue(query.ToInt64() > 0);

            var sb = new StringBuilder(8);
            var invalid = new IntPtr(-1);
            is_enabled = start_on_access = 77;
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_mdc_log_options(fapl, ref is_enabled, sb, ref invalid, ref start_on_access));
            Assert.AreEqual((byte)77, is_enabled);
            Assert.AreEqual((byte)77, start_on_access);
            var size = new IntPtr();

            Assert.IsTrue(
                H5P.get_mdc_log_options(fapl, ref is_enabled, sb, ref size,
                ref start_on_access) >= 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_metadata_read_attempts</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fget_metadata_read_attemptsTestSWMR1()
        {
            var fapl = H5F.get_access_plist(m_v3_test_file_swmr);

            Assert.IsTrue(fapl >= 0);

            uint attempts = 0;

            Assert.IsTrue(
                H5P.get_metadata_read_attempts(fapl, ref attempts) >= 0);
            Assert.IsTrue(attempts > 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_metadata_read_attempts</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5Fget_metadata_read_attemptsTestSWMR2()
        {
            var fapl = H5F.get_access_plist(m_v3_test_file_no_swmr);

            Assert.IsTrue(fapl >= 0);

            uint attempts = 0;

            Assert.IsTrue(
                H5P.get_metadata_read_attempts(fapl, ref attempts) >= 0);
            Assert.IsTrue(attempts > 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_append_flush</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Pset_append_flushTestSWMR1()
        {
            var dapl = H5P.create(H5P.DATASET_ACCESS);

            Assert.IsTrue(dapl >= 0);

            hsize_t[] boundary = { 1, 1 };

            H5D.append_cb_t cb = append_func;

            Assert.IsTrue(
                H5P.set_append_flush(dapl, 2, boundary, cb, IntPtr.Zero) >= 0);

            Assert.IsTrue(H5P.close(dapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_append_flush</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5Pset_append_flushTestSWMR2()
        {
            var dapl = H5P.create(H5P.DATASET_ACCESS);

            Assert.IsTrue(dapl >= 0);

            hsize_t[] boundary = { 1, 1 };

            H5D.append_cb_t cb = append_func;

            Assert.IsTrue(
                H5P.set_append_flush(dapl, 2, boundary, cb, IntPtr.Zero) >= 0);

            hsize_t[] check_boundary = { 0, 0, 0 };

            H5D.append_cb_t check_cb = null;

            var check_ptr = new IntPtr(4711);

            Assert.IsTrue(
                H5P.get_append_flush(dapl, 2, check_boundary, ref check_cb,
                ref check_ptr) >= 0);

            Assert.IsTrue(check_boundary[0] == 1);
            Assert.IsTrue(check_boundary[1] == 1);
            Assert.IsTrue(check_boundary[2] == 0);

            Assert.IsTrue(check_cb == cb);

            Assert.IsTrue(check_ptr == IntPtr.Zero);

            Assert.IsTrue(H5P.close(dapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_chunk_opts</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Pset_chunk_optsTestSWMR1()
        {
            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);

            // without chunking, H5Pset_chunk_opts will throw an error
            hsize_t[] dims = { 4711 };

            Assert.IsTrue(H5P.set_chunk(dcpl, 1, dims) >= 0);

            var opts = H5D.DONT_FILTER_PARTIAL_CHUNKS;

            Assert.IsTrue(H5P.set_chunk_opts(dcpl, opts) >= 0);

            Assert.IsTrue(H5P.close(dcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fset_mdc_log_options</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fset_mdc_log_optionsTestSWMR1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            hbool_t is_enabled = 1;
            var location = "mdc.log";
            hbool_t start_on_access = 0;

            Assert.IsTrue(
                H5P.set_mdc_log_options(fapl, is_enabled, location,
                start_on_access) >= 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fset_metadata_read_attempts</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fset_metadata_read_attemptsTestSWMR1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            uint attempts = 12;

            Assert.IsTrue(
                H5P.set_metadata_read_attempts(fapl, attempts) >= 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_object_flush_cb</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Pset_object_flush_cbTestSWMR1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            H5F.flush_cb_t cb = flush_func;

            Assert.IsTrue(
                H5P.set_object_flush_cb(fapl, cb, IntPtr.Zero) >= 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Pset_object_flush_cb</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5Pset_object_flush_cbTestSWMR2()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            H5F.flush_cb_t cb = flush_func;

            Assert.IsTrue(
                H5P.set_object_flush_cb(fapl, cb, IntPtr.Zero) >= 0);

            H5F.flush_cb_t check_cb = null;

            var check_ptr = new IntPtr(4711);

            Assert.IsTrue(
                H5P.get_object_flush_cb(fapl, ref check_cb,
                ref check_ptr) >= 0);

            Assert.IsTrue(check_cb == cb);

            Assert.IsTrue(check_ptr == IntPtr.Zero);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }
    }
}
