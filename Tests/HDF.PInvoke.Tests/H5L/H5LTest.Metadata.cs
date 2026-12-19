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
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5LTest
    {
        /// <summary>
        /// Exercises the native <c>H5Lget_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lget_infoTest1()
        {
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                            "A/B/C", m_lcpl) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(H5L.get_info(m_v0_test_file, "A/B/C", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            Assert.IsTrue(info.u.val_size.ToInt64() > 0);

            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "A/B/C", m_lcpl) >= 0);

            Assert.IsTrue(H5L.get_info(m_v2_test_file, "A/B/C", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            Assert.IsTrue(info.u.val_size.ToInt64() > 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lget_info</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Lget_infoTest2()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl)) >= 0);
            var info = new H5L.info_t();

            Assert.IsTrue(H5L.get_info(m_v0_test_file, "A/B/C/D", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.HARD);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            Assert.IsTrue(info.u.val_size.ToInt64() == 3896);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl)) >= 0);
            Assert.IsTrue(H5L.get_info(m_v2_test_file, "A/B/C/D", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.HARD);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            Assert.IsTrue(info.u.val_size.ToInt64() == 636);
        }

        /// <summary>
        /// Exercises the native <c>H5Lget_info_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lget_info_by_idxTest1()
        {
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                            "A", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                "AB", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                "ABC", m_lcpl) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(H5L.get_info_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1, ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            Assert.IsTrue(info.u.val_size.ToInt64() > 0);

            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "A", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "AB", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "ABC", m_lcpl) >= 0);

            Assert.IsTrue(H5L.get_info_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1, ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            Assert.IsTrue(info.u.val_size.ToInt64() > 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lget_name_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lget_name_by_idxTest1()
        {
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                            "A", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                "AB", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                "ABC", m_lcpl) >= 0);

            var buf_size = IntPtr.Zero;
            var size = H5L.get_name_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1, null, buf_size);

            Assert.IsTrue(size.ToInt32() == 2);
            buf_size = new IntPtr(size.ToInt32() + 1);
            var nameBuilder = new StringBuilder(buf_size.ToInt32());
            size = H5L.get_name_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1, nameBuilder,
                buf_size);

            Assert.IsTrue(nameBuilder.ToString() == "AB");

            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "A", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "AB", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "ABC", m_lcpl) >= 0);

            buf_size = IntPtr.Zero;
            size = H5L.get_name_by_idx(m_v2_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 1, null, buf_size);

            Assert.IsTrue(size.ToInt32() == 2);
            buf_size = new IntPtr(size.ToInt32() + 1);
            nameBuilder = new StringBuilder(buf_size.ToInt32());
            size = H5L.get_name_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1, nameBuilder,
                buf_size);

            Assert.IsTrue(nameBuilder.ToString() == "AB");
        }

        /// <summary>
        /// Exercises the native <c>H5Lget_name_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Lget_name_by_idxTest2()
        {
            var lcpl = H5P.copy(m_lcpl);

            Assert.IsTrue(lcpl >= 0);
            Assert.IsTrue(H5P.set_char_encoding(lcpl, H5T.cset_t.UTF8) >= 0);

            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(
                    H5L.create_external(m_v0_class_file_name, "/",
                            m_v0_class_file, m_utf8strings[i], lcpl) >= 0);
            }

            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                var buf_size = IntPtr.Zero;
                var size = H5L.get_name_by_idx(m_v0_test_file, ".",
                    H5.index_t.NAME, H5.iter_order_t.NATIVE, (hsize_t)i, null,
                    buf_size);
                buf_size = new IntPtr(size.ToInt32() + 1);
                var nameBuilder = new StringBuilder(buf_size.ToInt32());
                size = H5L.get_name_by_idx(m_v0_test_file, ".",
                    H5.index_t.NAME, H5.iter_order_t.NATIVE, (hsize_t)i, nameBuilder,
                    buf_size);
            }

            Assert.IsTrue(H5P.close(lcpl) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Lget_val</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lget_valTest1()
        {
            var sym_path = String.Join("/", m_utf8strings);
            var bytes = Encoding.UTF8.GetBytes(sym_path + "\0");

            Assert.IsTrue(
                H5L.create_soft(bytes, m_v0_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D" + "\0"), m_lcpl) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v0_test_file, "/A/B/C/D", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.SOFT);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            var size = info.u.val_size.ToInt32();

            Assert.IsTrue(size == 70);

            Assert.IsTrue(size == bytes.Length);

            var buf = new byte[size];

            var hnd = GCHandle.Alloc(buf, GCHandleType.Pinned);

            Assert.IsTrue(H5L.get_val(m_v0_test_file, "/A/B/C/D",
                hnd.AddrOfPinnedObject(), new IntPtr(buf.Length)) >= 0);
            hnd.Free();

            for (var i = 0; i < buf.Length - 1; ++i)
            {
                Assert.IsTrue(buf[i] == bytes[i]);
            }

            Assert.IsTrue(
                H5L.create_soft(bytes, m_v2_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D" + "\0"), m_lcpl) >= 0);

            info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v2_test_file, "/A/B/C/D", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.SOFT);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            size = info.u.val_size.ToInt32();

            Assert.IsTrue(size == 70);

            Assert.IsTrue(size == bytes.Length);

            buf = new byte[size - 1];

            hnd = GCHandle.Alloc(buf, GCHandleType.Pinned);

            Assert.IsTrue(H5L.get_val(m_v2_test_file, "/A/B/C/D",
                hnd.AddrOfPinnedObject(), new IntPtr(buf.Length)) >= 0);
            hnd.Free();

            for (var i = 0; i < buf.Length - 1; ++i)
            {
                Assert.IsTrue(buf[i] == bytes[i]);
            }
        }

        /// <summary>
        /// Exercises the native <c>H5Lget_val_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lget_val_by_idxTest1()
        {
            var sym_path = String.Join("/", m_utf8strings);
            var bytes = Encoding.UTF8.GetBytes(sym_path + "\0");

            Assert.IsTrue(
                H5L.create_soft(bytes, m_v0_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D" + "\0"), m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_soft(bytes, m_v0_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D1" + "\0"), m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_soft(bytes, m_v0_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D2" + "\0"), m_lcpl) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v0_test_file, "/A/B/C/D2", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.SOFT);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            var size = info.u.val_size.ToInt32();

            Assert.IsTrue(size == 70);

            Assert.IsTrue(size == bytes.Length);

            var buf = new byte[size - 1];

            var hnd = GCHandle.Alloc(buf, GCHandleType.Pinned);

            Assert.IsTrue(H5L.get_val_by_idx(m_v0_test_file, "/A/B/C",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 2,
                hnd.AddrOfPinnedObject(), new IntPtr(buf.Length)) >= 0);

            hnd.Free();

            for (var i = 0; i < buf.Length - 1; ++i)
            {
                Assert.IsTrue(buf[i] == bytes[i]);
            }

            Assert.IsTrue(
                H5L.create_soft(bytes, m_v2_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D" + "\0"), m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_soft(bytes, m_v2_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D1" + "\0"), m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_soft(bytes, m_v2_test_file,
                Encoding.ASCII.GetBytes("/A/B/C/D2" + "\0"), m_lcpl) >= 0);

            info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v0_test_file, "/A/B/C/D2", ref info) >= 0);
            Assert.IsTrue(info.type == H5L.type_t.SOFT);
            Assert.IsTrue(info.corder_valid == 0);
            Assert.IsTrue(info.cset == H5T.cset_t.ASCII);
            size = info.u.val_size.ToInt32();

            Assert.IsTrue(size == 70);

            Assert.IsTrue(size == bytes.Length);

            buf = new byte[size - 1];

            hnd = GCHandle.Alloc(buf, GCHandleType.Pinned);

            Assert.IsTrue(H5L.get_val_by_idx(m_v2_test_file, "/A/B/C",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 2,
                hnd.AddrOfPinnedObject(), new IntPtr(buf.Length)) >= 0);

            hnd.Free();

            for (var i = 0; i < buf.Length - 1; ++i)
            {
                Assert.IsTrue(buf[i] == bytes[i]);
            }
        }

        /// <summary>
        /// Exercises the native <c>H5Lunpack_elink_val</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lunpack_elink_valTest1()
        {
            // v0 file format

            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name, "/", m_v0_test_file,
                "A/B/C", m_lcpl) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v0_test_file, "A/B/C", ref info) >= 0);

            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            var size = new IntPtr(info.u.val_size.ToInt32());

            Assert.IsTrue(size.ToInt32() > 0);

            var buf = Marshal.AllocHGlobal(size.ToInt32());

            Assert.IsTrue(buf != IntPtr.Zero);
            Assert.IsTrue(
                H5L.get_val(m_v0_test_file, "A/B/C", buf, size) >= 0);

            uint flags = 0;
            var filename = new IntPtr();
            var obj_path = new IntPtr();

            Assert.IsTrue(
                H5L.unpack_elink_val(buf, size, ref flags, ref filename,
                ref obj_path) >= 0);

            Assert.IsTrue(
                Marshal.PtrToStringAnsi(filename) == m_v0_class_file_name);
            Assert.IsTrue(Marshal.PtrToStringAnsi(obj_path) == "/");

            Marshal.FreeHGlobal(buf);

            // v2 file format

            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name, "/", m_v2_test_file,
                "A/B/C", m_lcpl) >= 0);

            info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v2_test_file, "A/B/C", ref info) >= 0);

            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            size = new IntPtr(info.u.val_size.ToInt32());

            Assert.IsTrue(size.ToInt32() > 0);

            buf = Marshal.AllocHGlobal(size.ToInt32());

            Assert.IsTrue(buf != IntPtr.Zero);
            Assert.IsTrue(
                H5L.get_val(m_v2_test_file, "A/B/C", buf, size) >= 0);

            flags = 0;
            filename = new IntPtr();
            obj_path = new IntPtr();

            Assert.IsTrue(
                H5L.unpack_elink_val(buf, size, ref flags, ref filename,
                ref obj_path) >= 0);

            Assert.IsTrue(
                Marshal.PtrToStringAnsi(filename) == m_v2_class_file_name);
            Assert.IsTrue(Marshal.PtrToStringAnsi(obj_path) == "/");

            Marshal.FreeHGlobal(buf);
        }

        /// <summary>
        /// Exercises the native <c>H5Lunpack_elink_val</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Lunpack_elink_valTest2()
        {
            // v0 file format

            var bytes = Encoding.UTF8.GetBytes(m_utf8strings[0] + "\0");

            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name,
                Encoding.ASCII.GetBytes("/" + "\0"), m_v0_test_file,
                bytes, m_lcpl_utf8) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v0_test_file, bytes, ref info) >= 0);

            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            var size = new IntPtr(info.u.val_size.ToInt32());

            Assert.IsTrue(size.ToInt32() > 0);

            var buf = Marshal.AllocHGlobal(size.ToInt32());

            Assert.IsTrue(buf != IntPtr.Zero);
            Assert.IsTrue(
                H5L.get_val(m_v0_test_file, bytes, buf, size) >= 0);

            uint flags = 0;
            var filename = new IntPtr();
            var obj_path = new IntPtr();

            Assert.IsTrue(
                H5L.unpack_elink_val(buf, size, ref flags, ref filename,
                ref obj_path) >= 0);

            Assert.IsTrue(
                Marshal.PtrToStringAnsi(filename) == m_v0_class_file_name);
            Assert.IsTrue(Marshal.PtrToStringAnsi(obj_path) == "/");

            Marshal.FreeHGlobal(buf);

            // v2 file format

            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name,
                Encoding.ASCII.GetBytes("/" + "\0"), m_v2_test_file,
                bytes, m_lcpl_utf8) >= 0);

            info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v2_test_file, bytes, ref info) >= 0);

            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            size = new IntPtr(info.u.val_size.ToInt32());

            Assert.IsTrue(size.ToInt32() > 0);

            buf = Marshal.AllocHGlobal(size.ToInt32());

            Assert.IsTrue(buf != IntPtr.Zero);
            Assert.IsTrue(
                H5L.get_val(m_v2_test_file, bytes, buf, size) >= 0);

            flags = 0;
            filename = new IntPtr();
            obj_path = new IntPtr();

            Assert.IsTrue(
                H5L.unpack_elink_val(buf, size, ref flags, ref filename,
                ref obj_path) >= 0);

            Assert.IsTrue(
                Marshal.PtrToStringAnsi(filename) == m_v2_class_file_name);
            Assert.IsTrue(Marshal.PtrToStringAnsi(obj_path) == "/");

            Marshal.FreeHGlobal(buf);
        }

        /// <summary>
        /// Exercises the native <c>H5Lunpack_elink_val</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Lunpack_elink_valTest3()
        {
            // v0 file format

            var bytes = Encoding.UTF8.GetBytes(m_utf8strings[0] + "_unpack\0");

            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_class_file, bytes, m_lcpl_utf8)) >= 0);

            Assert.IsTrue(
                H5L.create_external(m_v0_class_file_name,
                bytes, m_v0_test_file, bytes, m_lcpl_utf8) >= 0);

            var info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v0_test_file, bytes, ref info) >= 0);

            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            var size = new IntPtr(info.u.val_size.ToInt32());

            Assert.IsTrue(size.ToInt32() > 0);

            var buf = Marshal.AllocHGlobal(size.ToInt32());

            Assert.IsTrue(buf != IntPtr.Zero);
            Assert.IsTrue(
                H5L.get_val(m_v0_test_file, bytes, buf, size) >= 0);

            uint flags = 0;
            var filename = new IntPtr();
            var obj_path = new IntPtr();

            Assert.IsTrue(
                H5L.unpack_elink_val(buf, size, ref flags, ref filename,
                ref obj_path) >= 0);

            Assert.IsTrue(
                Marshal.PtrToStringAnsi(filename) == m_v0_class_file_name);

            // the elink value is packed like this:
            // <file name>\0<object path>\0
            // the whole thing is of info.u.val_size

            var count = size.ToInt32() -
                (int)(obj_path.ToInt64() + 1 - filename.ToInt64()) - 1;
            var obj_path_buf = new byte[count];
            Marshal.Copy(obj_path, obj_path_buf, 0, count);

            Assert.IsTrue(
                Encoding.UTF8.GetString(obj_path_buf) == (m_utf8strings[0] + "_unpack"),
                String.Format("{0}", Encoding.UTF8.GetString(obj_path_buf)));

            Marshal.FreeHGlobal(buf);

            // v2 file format

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_class_file, bytes, m_lcpl_utf8)) >= 0);

            Assert.IsTrue(
                H5L.create_external(m_v2_class_file_name,
                bytes, m_v2_test_file, bytes, m_lcpl_utf8) >= 0);

            info = new H5L.info_t();

            Assert.IsTrue(
                H5L.get_info(m_v2_test_file, bytes, ref info) >= 0);

            Assert.IsTrue(info.type == H5L.type_t.EXTERNAL);
            size = new IntPtr(info.u.val_size.ToInt32());

            Assert.IsTrue(size.ToInt32() > 0);

            buf = Marshal.AllocHGlobal(size.ToInt32());

            Assert.IsTrue(buf != IntPtr.Zero);
            Assert.IsTrue(
                H5L.get_val(m_v2_test_file, bytes, buf, size) >= 0);

            flags = 0;
            filename = new IntPtr();
            obj_path = new IntPtr();

            Assert.IsTrue(
                H5L.unpack_elink_val(buf, size, ref flags, ref filename,
                ref obj_path) >= 0);

            Assert.IsTrue(
                Marshal.PtrToStringAnsi(filename) == m_v2_class_file_name);

            // the elink value is packed like this:
            // <file name>\0<object path>\0
            // the whole thing is of info.u.val_size

            count = size.ToInt32() -
                (int)(obj_path.ToInt64() + 1 - filename.ToInt64()) - 1;
            obj_path_buf = new byte[count];
            Marshal.Copy(obj_path, obj_path_buf, 0, count);

            Assert.IsTrue(
                Encoding.UTF8.GetString(obj_path_buf) == (m_utf8strings[0] + "_unpack"),
                String.Format("{0}", Encoding.UTF8.GetString(obj_path_buf)));

            Marshal.FreeHGlobal(buf);
        }
    }
}
