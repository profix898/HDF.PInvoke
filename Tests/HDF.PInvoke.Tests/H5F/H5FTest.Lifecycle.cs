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
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    public partial class H5FTest
    {
        /// <summary>
        /// Exercises the native <c>H5Fclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FcloseTest1()
        {
            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);
            file = H5F.open(fname, H5F.ACC_RDONLY);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5FcloseTest2()
        {
            Assert.IsFalse(H5F.close(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fcreate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FcreateTest1()
        {
            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_EXCL);

            // this is expected, because Path.GetTempFileName() creates
            // an empty file
            Assert.IsFalse(file >= 0);

            file = H5F.create(fname, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fflush</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FflushTest1()
        {
            Assert.IsTrue(
                H5F.flush(m_v0_class_file, H5F.scope_t.GLOBAL) >= 0);
            Assert.IsTrue(
                H5F.flush(m_v2_class_file, H5F.scope_t.GLOBAL) >= 0);
            Assert.IsTrue(
                H5F.flush(m_v0_class_file, H5F.scope_t.LOCAL) >= 0);
            Assert.IsTrue(
                H5F.flush(m_v2_class_file, H5F.scope_t.LOCAL) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fflush</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5FflushTest2()
        {
            Assert.IsFalse(
                H5F.flush(Utilities.InvalidId,
                            H5F.scope_t.GLOBAL) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fis_hdf5</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fis_hdf5Test1()
        {
            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);
            Assert.IsTrue(H5F.is_hdf5(fname) > 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fis_hdf5</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fis_hdf5Test2()
        {
            Assert.IsTrue(H5F.is_hdf5("") < 0);
            var fname = Path.GetTempFileName();

            Assert.IsTrue(H5F.is_hdf5(fname) == 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fmount</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FmountTest1()
        {
            var mount_point = H5G.create(m_v0_class_file, "A");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsTrue(H5F.mount(m_v0_class_file, "A", m_v0_test_file) >= 0);

            mount_point = H5G.create(m_v0_class_file, "B");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsTrue(H5F.mount(m_v0_class_file, "B", m_v2_test_file) >= 0);

            mount_point = H5G.create(m_v2_class_file, "C");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsTrue(H5F.mount(m_v2_class_file, "C", m_v0_class_file) >= 0);

            Assert.IsTrue(H5F.unmount(m_v2_class_file, "C") >= 0);
            Assert.IsTrue(H5F.unmount(m_v0_class_file, "B") >= 0);
            Assert.IsTrue(H5F.unmount(m_v0_class_file, "A") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fmount</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5FmountTest2()
        {
            var mount_point = H5G.create(m_v0_class_file, "AA");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsFalse(H5F.mount(mount_point, "AA",
                Utilities.InvalidId) >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);

            // can't mount a file onto itself
            mount_point = H5G.create(m_v0_class_file, "BB");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsFalse(
                H5F.mount(m_v0_class_file, "BB", m_v0_class_file) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fopen</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FopenTest1()
        {
            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);

            file = H5F.open(fname, H5F.ACC_RDONLY);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);

            file = H5F.open(fname, H5F.ACC_RDWR);

            Assert.IsTrue(file >= 0);
            Assert.IsTrue(H5F.close(file) >= 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fopen</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5FopenTest2()
        {
            Assert.IsFalse(
                H5F.open("", H5F.ACC_RDONLY) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Freopen</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FreopenTest1()
        {
            var file = H5F.reopen(m_v0_class_file);

            Assert.IsTrue(file >= 0);

            var file1 = H5F.reopen(m_v2_class_file);

            Assert.IsTrue(file1 >= 0);

            Assert.IsTrue(H5F.close(file) >= 0);
            Assert.IsTrue(H5F.close(file1) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Freopen</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5FreopenTest2()
        {
            Assert.IsFalse(
                H5F.reopen(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Funmount</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5FunmountTest1()
        {
            var mount_point = H5G.create(m_v0_class_file, "UA");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsTrue(H5F.mount(m_v0_class_file, "UA", m_v0_test_file) >= 0);

            mount_point = H5G.create(m_v0_class_file, "UB");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsTrue(H5F.mount(m_v0_class_file, "UB", m_v2_test_file) >= 0);

            mount_point = H5G.create(m_v2_class_file, "UC");

            Assert.IsTrue(mount_point >= 0);
            Assert.IsTrue(H5G.close(mount_point) >= 0);
            Assert.IsTrue(H5F.mount(m_v2_class_file, "UC", m_v0_class_file) >= 0);

            Assert.IsTrue(H5F.unmount(m_v2_class_file, "UC") >= 0);
            Assert.IsTrue(H5F.unmount(m_v0_class_file, "UB") >= 0);
            Assert.IsTrue(H5F.unmount(m_v0_class_file, "UA") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Funmount</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5FunmountTest2()
        {
            Assert.IsFalse(
                H5F.unmount(Utilities.InvalidId, "AA") >= 0);

            Assert.IsFalse(H5F.unmount(m_v0_class_file, "") >= 0);
        }
    }
}
