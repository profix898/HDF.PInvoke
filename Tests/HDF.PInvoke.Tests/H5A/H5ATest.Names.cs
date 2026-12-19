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
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5ATest
    {
        /// <summary>
        /// Exercises the native <c>H5Aget_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_nameTest1()
        {
            var buf_size = IntPtr.Zero;
            var size = IntPtr.Zero;
            var att = H5A.create(m_v2_test_file, "H5Aget_name",
                H5T.IEEE_F64LE, m_space_scalar);

            Assert.IsTrue(att >= 0);

            // pretend we don't know the size
            size = H5A.get_name(att, buf_size, (StringBuilder)null);

            Assert.IsTrue(size.ToInt32() == 11);
            buf_size = new IntPtr(size.ToInt32() + 1);
            var nameBuilder = new StringBuilder(buf_size.ToInt32());
            size = H5A.get_name(att, buf_size, nameBuilder);

            Assert.IsTrue(size.ToInt32() == 11);
            var name = nameBuilder.ToString();

            // names should match
            Assert.AreEqual("H5Aget_name", name);

            // read a truncated version
            buf_size = new IntPtr(3);
            nameBuilder = new StringBuilder(3);
            size = H5A.get_name(att, buf_size, nameBuilder);

            Assert.IsTrue(size.ToInt32() == 11);
            name = nameBuilder.ToString();

            // names won't match
            Assert.AreNotEqual("H5Aget_name", name);
            Assert.AreEqual("H5", name);

            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_nameTest2()
        {
            Assert.IsFalse(H5A.get_name(Utilities.InvalidId,
                IntPtr.Zero, (StringBuilder)null).ToInt32() >= 0);

            Assert.IsFalse(H5A.get_name(Utilities.InvalidId,
                IntPtr.Zero, (byte[])null).ToInt32() >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Aget_nameTest3()
        {
            var name = Encoding.UTF8.GetBytes(
                String.Join(":", m_utf8strings));
            var name_buf = new byte[name.Length + 1];
            Array.Copy(name, name_buf, name.Length);
            var att = H5A.create(m_v0_test_file, name_buf, H5T.IEEE_F64BE,
                m_space_scalar, m_acpl);

            Assert.IsTrue(att >= 0);

            var buf_size = H5A.get_name(att, IntPtr.Zero, (byte[])null) + 1;

            Assert.IsTrue(buf_size.ToInt32() > 1);
            var buf = new byte[buf_size.ToInt32()];

            Assert.IsTrue(H5A.get_name(att, buf_size, buf).ToInt32() >= 0);

            for (var i = 0; i < buf.Length; ++i)
            {
                Assert.IsTrue(name_buf[i] == buf[i]);
            }

            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Aget_nameTest4()
        {
            var name = Encoding.UTF8.GetBytes(
                String.Join(":", m_utf8strings));
            var name_buf = new byte[name.Length + 1];
            Array.Copy(name, name_buf, name.Length);
            var att = H5A.create(m_v2_test_file, name_buf, H5T.IEEE_F64BE,
                m_space_scalar, m_acpl);

            Assert.IsTrue(att >= 0);

            var buf_size = H5A.get_name(att, IntPtr.Zero, (byte[])null) + 1;

            Assert.IsTrue(buf_size.ToInt32() > 1);
            var buf = new byte[buf_size.ToInt32()];

            Assert.IsTrue(H5A.get_name(att, buf_size, buf).ToInt32() >= 0);

            for (var i = 0; i < buf.Length; ++i)
            {
                Assert.IsTrue(name_buf[i] == buf[i]);
            }

            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_name_by_idxTest1()
        {
            var att = H5A.create(m_v2_test_file, "H5Aget_name",
                H5T.IEEE_F64LE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            att = H5A.create(m_v2_test_file, "H5Aget_name_by_idx",
                H5T.STD_I16LE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            var buf_size = IntPtr.Zero;
            var size = IntPtr.Zero;
            var nameBuilder = new StringBuilder(19);
            buf_size = new IntPtr(19);
            size = H5A.get_name_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE,
                0, nameBuilder, buf_size);

            Assert.IsTrue(size.ToInt32() == 11);
            var name = nameBuilder.ToString();

            // names should match
            Assert.AreEqual("H5Aget_name", name);

            nameBuilder.Clear();
            size = H5A.get_name_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE,
                1, nameBuilder, buf_size);

            Assert.IsTrue(size.ToInt32() == 18);
            name = nameBuilder.ToString();

            // names should match
            Assert.AreEqual("H5Aget_name_by_idx", name);

            // read a truncated version
            buf_size = new IntPtr(3);
            nameBuilder = new StringBuilder(3);
            size = H5A.get_name_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE,
                1, nameBuilder, buf_size);

            Assert.IsTrue(size.ToInt32() == 18);
            name = nameBuilder.ToString();

            // names won't match
            Assert.AreNotEqual("H5Aget_name_by_idx", name);
            Assert.AreEqual("H5", name);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_name_by_idxTest2()
        {
            Assert.IsFalse(H5A.get_name_by_idx(Utilities.InvalidId,
                ".", H5.index_t.NAME, H5.iter_order_t.NATIVE,
                            0, null, IntPtr.Zero).ToInt32() >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name_by_idx</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Aget_name_by_idxTest3()
        {
            var att = H5A.create(m_v0_test_file, "H5Aget_name",
                H5T.IEEE_F64LE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            att = H5A.create(m_v0_test_file, "H5Aget_name_by_idx",
                H5T.STD_I16LE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            var name = Encoding.UTF8.GetBytes(
                String.Join(":", m_utf8strings));
            var name_buf = new byte[name.Length + 1];
            Array.Copy(name, name_buf, name.Length);
            att = H5A.create(m_v0_test_file, name_buf, H5T.IEEE_F64BE,
                m_space_scalar, m_acpl);

            Assert.IsTrue(att >= 0);

            var buf_size = H5A.get_name(att, IntPtr.Zero, (byte[])null) + 1;

            Assert.IsTrue(buf_size.ToInt32() > 1);
            var buf = new byte[buf_size.ToInt32()];

            Assert.IsTrue(
                H5A.get_name_by_idx(m_v0_test_file,
                Encoding.ASCII.GetBytes("." + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 2, buf, buf_size).ToInt32() >= 0);

            for (var i = 0; i < buf.Length; ++i)
            {
                Assert.IsTrue(name_buf[i] == buf[i]);
            }

            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_name_by_idx</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Aget_name_by_idxTest4()
        {
            var att = H5A.create(m_v2_test_file, "H5Aget_name",
                H5T.IEEE_F64LE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            att = H5A.create(m_v2_test_file, "H5Aget_name_by_idx",
                H5T.STD_I16LE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            var name = Encoding.UTF8.GetBytes(
                String.Join(":", m_utf8strings));
            var name_buf = new byte[name.Length + 1];
            Array.Copy(name, name_buf, name.Length);
            att = H5A.create(m_v2_test_file, name_buf, H5T.IEEE_F64BE,
                m_space_scalar, m_acpl);

            Assert.IsTrue(att >= 0);

            var buf_size = H5A.get_name(att, IntPtr.Zero, (byte[])null) + 1;

            Assert.IsTrue(buf_size.ToInt32() > 1);
            var buf = new byte[buf_size.ToInt32()];

            Assert.IsTrue(
                H5A.get_name_by_idx(m_v2_test_file,
                Encoding.ASCII.GetBytes("." + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 2, buf, buf_size).ToInt32() >= 0);

            for (var i = 0; i < buf.Length; ++i)
            {
                Assert.IsTrue(name_buf[i] == buf[i]);
            }

            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aiterate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AiterateTest1()
        {
            var att = H5A.create(m_v2_test_file, "IEEE_F32BE",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "IEEE_F64BE", H5T.IEEE_F64BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "NATIVE_B8", H5T.NATIVE_B8,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5A.operator_t cb = DelegateMethod;

            Assert.IsTrue(H5A.iterate(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            att = H5A.create(m_v0_test_file, "IEEE_F32BE",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "IEEE_F64BE", H5T.IEEE_F64BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "NATIVE_B8", H5T.NATIVE_B8,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            al.Clear();
            n = 0;

            Assert.IsTrue(H5A.iterate(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Aiterate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AiterateTest2()
        {
            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5A.operator_t cb = DelegateMethod;

            Assert.IsFalse(
                H5A.iterate(Utilities.InvalidId,
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n,
                cb, op_data) >= 0);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Aiterate</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5AiterateTest3()
        {
            var att = H5A.create(m_v2_test_file, "IEEE_F32BE",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "IEEE_F64BE", H5T.IEEE_F64BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "NATIVE_B8", H5T.NATIVE_B8,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5A.operator_t cb = DelegateMethod;

            Assert.IsTrue(H5A.iterate(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            att = H5A.create(m_v0_test_file, "IEEE_F32BE",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "IEEE_F64BE", H5T.IEEE_F64BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "NATIVE_B8", H5T.NATIVE_B8,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            al.Clear();
            n = 0;

            Assert.IsTrue(H5A.iterate(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Aiterate</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5AiterateTest4()
        {
            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5A.operator_t cb = DelegateMethod;

            Assert.IsFalse(
                H5A.iterate(Utilities.InvalidId,
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n,
                cb, op_data) >= 0);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Aiterate_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aiterate_by_nameTest1()
        {
            var att = H5A.create(m_v2_test_file, "IEEE_F32BE",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "IEEE_F64BE", H5T.IEEE_F64BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "NATIVE_B8", H5T.NATIVE_B8,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            var al = new ArrayList();
            hsize_t n = 0;

            // if we define the callback as lambda we can simple capture the array list
            H5A.operator_t cb = (hid_t location_id, IntPtr attr_name, ref H5A.info_t ainfo, IntPtr op_data
            ) =>
            {
                Assert.IsTrue(op_data.ToInt64() == -99);
                var len = 0;

                while (Marshal.ReadByte(attr_name, len) != 0)
                {
                    ++len;
                }

                var buf = new byte[len];
                Marshal.Copy(attr_name, buf, 0, len);
                al.Add(Encoding.UTF8.GetString(buf));

                return 0;
            };

            Assert.IsTrue(H5A.iterate_by_name(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n, cb,
                // the op_data argument is simply tested as a constant
                new IntPtr(-99)) >= 0);

            // we should have 3 elements in the array list [now obsolete]
            Assert.IsTrue(al.Count == 3);
            Assert.IsFalse(al.ToArray().Any(s => s == null || String.IsNullOrEmpty(s.ToString())));

            // let's be specific
            Assert.IsTrue(al[0].ToString() == "IEEE_F32BE");
            Assert.IsTrue(al[1].ToString() == "IEEE_F64BE");
            Assert.IsTrue(al[2].ToString() == "NATIVE_B8");

            att = H5A.create(m_v0_test_file, "IEEE_F32BE",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "IEEE_F64BE", H5T.IEEE_F64BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "NATIVE_B8", H5T.NATIVE_B8,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            al.Clear();
            n = 0;

            Assert.IsTrue(H5A.iterate_by_name(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n, cb,
                new IntPtr(-99)) >= 0);

            // we should have 3 elements in the array list [now obsolete]
            Assert.IsTrue(al.Count == 3);
            Assert.IsFalse(al.ToArray().Any(s => s == null || String.IsNullOrEmpty(s.ToString())));

            // let's be specific
            Assert.IsTrue(al[0].ToString() == "IEEE_F32BE");
            Assert.IsTrue(al[1].ToString() == "IEEE_F64BE");
            Assert.IsTrue(al[2].ToString() == "NATIVE_B8");
        }

        /// <summary>
        /// Exercises the native <c>H5Aiterate_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aiterate_by_nameTest2()
        {
            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5A.operator_t cb = DelegateMethod;

            Assert.IsFalse(
                H5A.iterate_by_name(Utilities.InvalidId, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n,
                cb, op_data) >= 0);

            hnd.Free();
        }
    }
}
