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
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5FTest
    {
        /// <summary>
        /// Exercises the native <c>H5Fget_access_plist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_access_plistTest1()
        {
            var fapl = H5F.get_access_plist(m_v0_class_file);

            Assert.IsTrue(fapl >= 0);
            Assert.IsTrue(H5P.close(fapl) >= 0);
            fapl = H5F.get_access_plist(m_v2_class_file);

            Assert.IsTrue(fapl >= 0);
            Assert.IsTrue(H5P.close(fapl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_access_plist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_access_plistTest2()
        {
            Assert.IsFalse(
                H5F.get_access_plist(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_create_plist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_create_plistTest1()
        {
            var fcpl = H5F.get_create_plist(m_v0_class_file);

            Assert.IsTrue(fcpl >= 0);
            Assert.IsTrue(H5P.close(fcpl) >= 0);
            fcpl = H5F.get_create_plist(m_v2_class_file);

            Assert.IsTrue(fcpl >= 0);
            Assert.IsTrue(H5P.close(fcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_create_plist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_create_plistTest2()
        {
            Assert.IsFalse(
                H5F.get_create_plist(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_files_image</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_files_imageTest1()
        {
            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);

            var buf_len = new IntPtr();
            var size = H5F.get_file_image(file, IntPtr.Zero, buf_len);

            Assert.IsTrue(size.ToInt32() > 0);

            var buf = H5.allocate_memory(new IntPtr(size.ToInt32()), 1);

            Assert.IsTrue(buf != IntPtr.Zero);

            Assert.AreEqual(size, H5F.get_file_image(file, buf, size));

            Assert.IsTrue(H5.free_memory(buf) >= 0);

            Assert.IsTrue(H5F.close(file) >= 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_files_image</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_files_imageTest2()
        {
            var fname = Path.GetTempFileName();
            var file = H5F.create(fname, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);

            var buf_len = new IntPtr();
            var size = H5F.get_file_image(file, IntPtr.Zero, buf_len);

            Assert.IsTrue(size.ToInt32() > 0);

            var buf = Marshal.AllocHGlobal((int)size);

            Assert.IsTrue(buf != IntPtr.Zero);

            Assert.AreEqual(size, H5F.get_file_image(file, buf, size));

            Marshal.FreeHGlobal(buf);

            Assert.IsTrue(H5F.close(file) >= 0);
            File.Delete(fname);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_filesize</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_filesizeTest1()
        {
            hsize_t size = 0;

            Assert.IsTrue(H5F.get_filesize(m_v0_class_file, ref size) >= 0);
            Assert.IsTrue(H5F.get_filesize(m_v2_class_file, ref size) >= 0);
            Assert.IsTrue(H5F.get_filesize(m_v0_test_file, ref size) >= 0);

            // the next two are "empty" and have a predictable size
            Assert.IsTrue(size == 65536, String.Format("File size: {0}", size));
            Assert.IsTrue(H5F.get_filesize(m_v2_test_file, ref size) >= 0);
            Assert.IsTrue(size == 65536, String.Format("File size: {0}", size));
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_filesize</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_filesizeTest2()
        {
            hsize_t size = 0;

            Assert.IsFalse(H5F.get_filesize(Utilities.InvalidId,
                ref size) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_freespace</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_freespaceTest1()
        {
            Assert.IsTrue(H5F.get_freespace(m_v0_class_file) >= 0);
            Assert.IsTrue(H5F.get_freespace(m_v2_class_file) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_freespace</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_freespaceTest2()
        {
            Assert.IsFalse(
                H5F.get_freespace(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_infoTest1()
        {
            var info = new H5F.info_t();

            Assert.IsTrue(H5F.get_info(m_v0_class_file, ref info) >= 0);
            Assert.IsTrue(H5F.get_info(m_v2_class_file, ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_info</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_infoTest2()
        {
            var info = new H5F.info_t();

            Assert.IsFalse(
                H5F.get_info(Utilities.InvalidId, ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_intent</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_intentTest1()
        {
            uint intent = 4711;

            Assert.IsTrue(H5F.get_intent(m_v0_class_file, ref intent) >= 0);
            Assert.IsTrue(H5F.get_intent(m_v2_class_file, ref intent) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_intent</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_intentTest2()
        {
            uint intent = 4711;

            Assert.IsFalse(
                H5F.get_intent(Utilities.InvalidId,
                ref intent) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_nameTest1()
        {
            var nameBuilder = new StringBuilder(256);

            Assert.IsTrue(
                H5F.get_name(m_v0_test_file, nameBuilder,
                new IntPtr(nameBuilder.Capacity)).ToInt32() >= 0);

            var name = nameBuilder.ToString();

            // names should match
            Assert.AreEqual(m_v0_test_file_name, name);

            Assert.IsTrue(
                H5F.get_name(m_v2_test_file, nameBuilder,
                new IntPtr(nameBuilder.Capacity)).ToInt32() >= 0);

            name = nameBuilder.ToString();

            // names should match
            Assert.AreEqual(m_v2_test_file_name, name);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_nameTest2()
        {
            var nameBuilder = new StringBuilder(256);

            Assert.IsTrue(
                H5F.get_name(Utilities.InvalidId, nameBuilder,
                new IntPtr(nameBuilder.Capacity)).ToInt32() < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_obj_count</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_obj_countTest1()
        {
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file, H5F.OBJ_ALL).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file,
                H5F.OBJ_DATASET).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file,
                H5F.OBJ_GROUP).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file,
                H5F.OBJ_DATATYPE).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file,
                H5F.OBJ_ATTR).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file,
                H5F.OBJ_ALL).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v0_class_file,
                H5F.OBJ_LOCAL).ToInt32() < 0);

            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file, H5F.OBJ_ALL).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file,
                H5F.OBJ_DATASET).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file,
                H5F.OBJ_GROUP).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file,
                H5F.OBJ_DATATYPE).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file,
                H5F.OBJ_ATTR).ToInt32() >= 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file,
                H5F.OBJ_ALL).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_class_file,
                H5F.OBJ_LOCAL).ToInt32() < 0);

            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file, H5F.OBJ_ALL).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file,
                H5F.OBJ_DATASET).ToInt32() == 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file,
                H5F.OBJ_GROUP).ToInt32() == 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file,
                H5F.OBJ_DATATYPE).ToInt32() == 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file,
                H5F.OBJ_ATTR).ToInt32() == 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file,
                H5F.OBJ_ALL).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_count(m_v2_test_file,
                H5F.OBJ_LOCAL).ToInt32() < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_obj_count</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_obj_countTest2()
        {
            Assert.IsFalse(
                H5F.get_obj_count(Utilities.InvalidId,
                            H5F.OBJ_ALL).ToInt32() >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_obj_ids</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_obj_idsTest1()
        {
            var buf = H5.allocate_memory(new IntPtr(10 * sizeof(hid_t)), 0);

            Assert.IsTrue(
                H5F.get_obj_ids(m_v0_class_file, H5F.OBJ_ALL, new IntPtr(10),
                buf).ToInt32() > 0);
            Assert.IsTrue(
                H5F.get_obj_ids(m_v2_class_file, H5F.OBJ_ALL, new IntPtr(10),
                buf).ToInt32() > 0);

            Assert.IsTrue(H5.free_memory(buf) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_obj_ids</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_obj_idsTest2()
        {
            var buf = H5.allocate_memory(new IntPtr(10 * sizeof(hid_t)), 0);

            Assert.IsFalse(
                H5F.get_obj_ids(Utilities.InvalidId,
                H5F.OBJ_ALL, new IntPtr(10), buf).ToInt32() > 0);
            Assert.IsTrue(H5.free_memory(buf) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_vfd_handle</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_vfd_handleTest1()
        {
            var hnd = IntPtr.Zero;

            Assert.IsTrue(
                H5F.get_vfd_handle(m_v0_class_file, H5P.DEFAULT, ref hnd) >= 0);
            Assert.IsTrue(hnd != IntPtr.Zero);
            Assert.IsTrue(
                H5F.get_vfd_handle(m_v2_class_file, H5P.DEFAULT, ref hnd) >= 0);
            Assert.IsTrue(hnd != IntPtr.Zero);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_vfd_handle</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_vfd_handleTest2()
        {
            var hnd = new IntPtr();

            Assert.IsFalse(
                H5F.get_vfd_handle(Utilities.InvalidId,
                H5P.DEFAULT, ref hnd) >= 0);
        }
    }
}
