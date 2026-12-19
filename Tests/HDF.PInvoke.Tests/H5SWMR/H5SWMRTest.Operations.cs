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
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5SWMRTest
    {
        /// <summary>
        /// Checks that the high-level append callback receives the configured user-data pointer.
        /// </summary>
        public herr_t DOappend_func
            (hid_t dataset_id, IntPtr cur_dims, IntPtr op_data)
        {
            Assert.IsTrue(op_data.ToInt32() == 99);

            return 0;
        }

        /// <summary>
        /// Exercises the native <c>H5DOappend</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5DOappendTestSWMR1()
        {
            hsize_t[] dims = { 6, 0 };
            hsize_t[] maxdims = { 6, H5S.UNLIMITED };
            hsize_t[] chunk_dims = { 2, 5 };
            var cbuf = new int[6];

            var dsp = H5S.create_simple(2, dims, maxdims);

            Assert.IsTrue(dsp >= 0);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            Assert.IsTrue(H5P.set_chunk(dcpl, 2, chunk_dims) >= 0);

            hsize_t[] boundary = { 0, 1 };

            var dapl = H5P.create(H5P.DATASET_ACCESS);

            Assert.IsTrue(dapl >= 0);
            H5D.append_cb_t cb = DOappend_func;

            Assert.IsTrue(
                H5P.set_append_flush(dapl, 2, boundary, cb, new IntPtr(99)) >= 0);

            var dst = H5D.create(m_v3_test_file_swmr, "dset",
                H5T.NATIVE_INT, dsp, H5P.DEFAULT, dcpl, dapl);

            Assert.IsTrue(dst >= 0);

            var hnd = GCHandle.Alloc(cbuf, GCHandleType.Pinned);

            for (var i = 0; i < 3; ++i)
            {
                for (var j = 0; j < 6; ++j)
                {
                    cbuf[j] = ((i * 6) + (j + 1)) * -1;
                }

                Assert.IsTrue(
                    H5DO.append(dst, H5P.DEFAULT, 1, new IntPtr(1),
                    H5T.NATIVE_INT, hnd.AddrOfPinnedObject()) >= 0);
            }

            hnd.Free();

            Assert.IsTrue(H5D.close(dst) >= 0);
            Assert.IsTrue(H5P.close(dapl) >= 0);
            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(dsp) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5DOappend</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5DOappendTestSWMR2()
        {
            hsize_t[] dims = { 0 };
            hsize_t[] maxdims = { H5S.UNLIMITED };
            hsize_t[] chunk_dims = { 10 };
            uint[] cbuf = { 123, 456, 789 };

            var dsp = H5S.create_simple(1, dims, maxdims);

            Assert.IsTrue(dsp >= 0);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            Assert.IsTrue(H5P.set_chunk(dcpl, 1, chunk_dims) >= 0);

            var dst = H5D.create(m_v3_test_file_no_swmr, "dset1",
                H5T.NATIVE_UINT, dsp, H5P.DEFAULT, dcpl, H5P.DEFAULT);

            Assert.IsTrue(dst >= 0);

            var hnd = GCHandle.Alloc(cbuf, GCHandleType.Pinned);

            Assert.IsTrue(
                H5DO.append(dst, H5P.DEFAULT, 0, new IntPtr(3),
                H5T.NATIVE_UINT, hnd.AddrOfPinnedObject()) >= 0);

            hnd.Free();

            Assert.IsTrue(H5D.close(dst) >= 0);
            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(dsp) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dflush</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5DflushTestSWMR1()
        {
            hsize_t[] dims = { 6, 6 };
            hsize_t[] maxdims = { 6, H5S.UNLIMITED };
            hsize_t[] chunk_dims = { 2, 5 };
            var cbuf = new int[36];

            var dsp = H5S.create_simple(2, dims, maxdims);

            Assert.IsTrue(dsp >= 0);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            Assert.IsTrue(H5P.set_chunk(dcpl, 2, chunk_dims) >= 0);

            var dst = H5D.create(m_v3_test_file_no_swmr, "dset",
                H5T.NATIVE_INT, dsp, H5P.DEFAULT, dcpl);

            Assert.IsTrue(dst >= 0);

            var hnd = GCHandle.Alloc(cbuf, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dst, H5T.NATIVE_INT, H5S.ALL, H5S.ALL,
                H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);

            hnd.Free();

            Assert.IsTrue(H5D.flush(dst) >= 0);

            Assert.IsTrue(H5D.close(dst) >= 0);
            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(dsp) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dflush</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5DflushTestSWMR2()
        {
            hsize_t[] dims = { 6, 6 };
            hsize_t[] maxdims = { 6, H5S.UNLIMITED };
            hsize_t[] chunk_dims = { 2, 5 };
            var cbuf = new int[36];

            var dsp = H5S.create_simple(2, dims, maxdims);

            Assert.IsTrue(dsp >= 0);

            var dcpl = H5P.create(H5P.DATASET_CREATE);

            Assert.IsTrue(dcpl >= 0);
            Assert.IsTrue(H5P.set_chunk(dcpl, 2, chunk_dims) >= 0);

            var dst = H5D.create(m_v3_test_file_swmr, "dset",
                H5T.NATIVE_INT, dsp, H5P.DEFAULT, dcpl);

            Assert.IsTrue(dst >= 0);

            var hnd = GCHandle.Alloc(cbuf, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dst, H5T.NATIVE_INT, H5S.ALL, H5S.ALL,
                H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);

            hnd.Free();

            Assert.IsTrue(H5D.flush(dst) >= 0);

            Assert.IsTrue(H5D.close(dst) >= 0);
            Assert.IsTrue(H5P.close(dcpl) >= 0);
            Assert.IsTrue(H5S.close(dsp) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Drefresh</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5DrefreshTestSWMR1()
        {
            var dst = H5D.open(m_v3_class_file, "int6x6");

            Assert.IsTrue(dst >= 0);
            Assert.IsTrue(H5D.refresh(dst) >= 0);
            Assert.IsTrue(H5D.close(dst) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_intent</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fget_intentTestSWMR1()
        {
            uint intent = 0;

            Assert.IsTrue(H5F.get_intent(m_v3_class_file, ref intent) >= 0);
            Assert.IsTrue((intent & H5F.ACC_SWMR_WRITE) > 0);

            Assert.IsTrue(
                H5F.get_intent(m_v3_test_file_no_swmr, ref intent) >= 0);
            Assert.IsTrue((intent & H5F.ACC_SWMR_WRITE) == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_metadata_read_retry_info</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fget_metadata_read_retry_infoTestSWMR1()
        {
            var info = new H5F.retry_info_t();

            info.retries0 = new IntPtr(10);
            info.retries6 = new IntPtr(60);
            info.retries14 = new IntPtr(140);
            info.retries20 = new IntPtr(200);

            Assert.IsTrue(
                H5F.get_metadata_read_retry_info(m_v3_test_file_swmr,
                ref info) >= 0);

            Assert.IsTrue(info.nbins == 2);

            Assert.IsTrue(info.retries0 == IntPtr.Zero);
            Assert.IsTrue(info.retries6 == IntPtr.Zero);
            Assert.IsTrue(info.retries14 == IntPtr.Zero);
            Assert.IsTrue(info.retries20 == IntPtr.Zero);
        }

        /// <summary>
        /// Exercises the native <c>H5Fstart_mdc_logging</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fstart_mdc_loggingTestSWMR1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);
            Assert.IsTrue(
                H5P.set_libver_bounds(fapl, H5F.libver_t.LATEST) >= 0);

            hbool_t is_enabled = 1;
            var location = Path.GetTempFileName();
            hbool_t start_on_access = 0;

            Assert.IsTrue(
                H5P.set_mdc_log_options(fapl, is_enabled, location,
                start_on_access) >= 0);

            var fileName = Path.GetTempFileName();
            var file = H5F.create(fileName, H5F.ACC_TRUNC, H5P.DEFAULT, fapl);

            Assert.IsTrue(file >= 0);

            Assert.IsTrue(H5F.start_mdc_logging(file) >= 0);

            var group = H5G.create(file, "/A/B/C", m_lcpl);

            Assert.IsTrue(group >= 0);
            Assert.IsTrue(H5G.close(group) >= 0);

            Assert.IsTrue(H5F.stop_mdc_logging(file) >= 0);

            Assert.IsTrue(H5F.close(file) >= 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);

            File.Delete(fileName);
            File.Delete(location);
        }

        /// <summary>
        /// Exercises the native <c>H5Fstart_swmr_write</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fstart_swmr_writeTestSWMR1()
        {
            Assert.IsFalse(H5F.start_swmr_write(m_v3_test_file_swmr) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fstart_swmr_write</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5Fstart_swmr_writeTestSWMR2()
        {
            Assert.IsTrue(H5F.start_swmr_write(m_v3_test_file_no_swmr) >= 0);
            uint intent = 0;

            Assert.IsTrue(
                H5F.get_intent(m_v3_test_file_no_swmr, ref intent) >= 0);
            Assert.IsTrue((intent & H5F.ACC_SWMR_WRITE) > 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Odisable_mdc_flushes</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Odisable_mdc_flushesTestSWMR1()
        {
            var grp = H5G.create(m_v3_test_file_swmr, "/A/B/C", m_lcpl);

            Assert.IsTrue(grp >= 0);
            Assert.IsTrue(H5O.disable_mdc_flushes(grp) >= 0);
            Assert.IsTrue(H5G.flush(grp) >= 0);
            Assert.IsTrue(H5G.close(grp) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Odisable_mdc_flushes</c> operation in scenario SWMR2.
        /// </summary>
        [TestMethod]
        public void H5Odisable_mdc_flushesTestSWMR2()
        {
            var grp = H5G.create(m_v3_test_file_no_swmr, "/A/B/C", m_lcpl);

            Assert.IsTrue(grp >= 0);
            Assert.IsTrue(H5O.disable_mdc_flushes(grp) >= 0);
            Assert.IsTrue(H5G.flush(grp) >= 0);
            Assert.IsTrue(H5G.close(grp) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Odisable_mdc_flushes</c> operation in scenario SWMR3.
        /// </summary>
        [TestMethod]
        public void H5Odisable_mdc_flushesTestSWMR3()
        {
            var grp = H5G.create(m_v3_test_file_swmr, "/A/B/C", m_lcpl);

            Assert.IsTrue(grp >= 0);

            hbool_t flag = 11;

            Assert.IsTrue(H5O.are_mdc_flushes_disabled(grp, ref flag) >= 0);
            Console.WriteLine(flag);

            Assert.IsTrue(flag == 0);

            Assert.IsTrue(H5O.disable_mdc_flushes(grp) >= 0);

            Assert.IsTrue(H5O.are_mdc_flushes_disabled(grp, ref flag) >= 0);
            Assert.IsTrue(flag > 0);

            Assert.IsTrue(H5G.flush(grp) >= 0);

            Assert.IsTrue(H5G.close(grp) >= 0);
        }
    }
}
