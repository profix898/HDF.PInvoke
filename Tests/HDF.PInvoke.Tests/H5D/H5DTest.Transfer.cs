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
        /// Exercises the native <c>H5Dfill</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DfillTest1()
        {
            hsize_t[] dims = { 10 };
            var space = H5S.create_simple(1, dims, null);

            Assert.IsTrue(H5S.select_all(space) >= 0);

            var v = new double[10];
            var fill = 1.0;

            var v_hnd = GCHandle.Alloc(v, GCHandleType.Pinned);
            var fill_hnd = GCHandle.Alloc(fill, GCHandleType.Pinned);

            Assert.IsTrue(
                H5D.fill(fill_hnd.AddrOfPinnedObject(), H5T.NATIVE_DOUBLE,
                v_hnd.AddrOfPinnedObject(), H5T.NATIVE_DOUBLE, space) >= 0);
            fill_hnd.Free();
            v_hnd.Free();

            for (var i = 0; i < v.Length; ++i)
            {
                Assert.IsTrue(v[i] == 1.0);
            }

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dfill</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5DfillTest2()
        {
            hsize_t[] dims = { 5 };
            var space = H5S.create_simple(1, dims, null);

            Assert.IsTrue(H5S.select_all(space) >= 0);

            var v = new double[5] { 0.0, 1.0, 2.0, 3.0, 4.0 };
            var v_hnd = GCHandle.Alloc(v, GCHandleType.Pinned);

            Assert.IsTrue(
                H5D.fill(IntPtr.Zero, H5T.NATIVE_DOUBLE,
                v_hnd.AddrOfPinnedObject(), H5T.NATIVE_DOUBLE, space) >= 0);
            v_hnd.Free();

            for (var i = 0; i < v.Length; ++i)
            {
                Assert.IsTrue(v[i] == 0.0);
            }

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Diterate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DiterateTest1()
        {
            int[] buf = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

            var count_ptr = Marshal.AllocHGlobal(sizeof(int));
            Marshal.WriteInt32(count_ptr, 0);

            hsize_t[] dims = { 10 };
            var space = H5S.create_simple(1, dims, null);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);

            var buf_hnd = GCHandle.Alloc(buf, GCHandleType.Pinned);

            H5D.operator_t cb = DelegateMethod;

            Assert.IsTrue(
                H5D.iterate(buf_hnd.AddrOfPinnedObject(), H5T.NATIVE_INT,
                space, cb, count_ptr) >= 0);

            buf_hnd.Free();

            var count = Marshal.ReadInt32(count_ptr);

            // expect the sum of the buffer elements
            Assert.IsTrue(count == 45);

            Assert.IsTrue(H5S.close(space) >= 0);
            Marshal.FreeHGlobal(count_ptr);
        }

        /// <summary>
        /// Exercises the native <c>H5Dread</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DreadTest1()
        {
            var rdata = new byte[512];

            var mem_type = H5T.copy(H5T.C_S1);

            Assert.IsTrue(H5T.set_size(mem_type, new IntPtr(2)) >= 0);

            var hnd = GCHandle.Alloc(rdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.read(m_v0_ascii_dset, mem_type, H5S.ALL,
                H5S.ALL, H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);

            for (var i = 0; i < 256; ++i)
            {
                // H5T.FORTRAN_S1 is space (= ASCII dec. 32) padded
                if (i != 32)
                {
                    Assert.IsTrue(rdata[2 * i] == (byte)i);
                }
                else
                {
                    Assert.IsTrue(rdata[64] == (byte)0);
                }

                Assert.IsTrue(rdata[2 * i + 1] == (byte)0);
            }

            hnd.Free();

            Assert.IsTrue(H5T.close(mem_type) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dread</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5DreadTest2()
        {
            var mem_type = H5T.create(H5T.class_t.STRING, H5T.VARIABLE);

            Assert.IsTrue(H5T.set_cset(mem_type, H5T.cset_t.UTF8) >= 0);
            Assert.IsTrue(H5T.set_strpad(mem_type, H5T.str_t.NULLTERM) >= 0);

            var fspace = H5D.get_space(m_v0_utf8_dset);

            Assert.IsTrue(fspace >= 0);

            var count = H5S.get_simple_extent_npoints(fspace);

            Assert.IsTrue(count > 0);
            Assert.IsTrue(H5S.close(fspace) >= 0);

            var rdata = new IntPtr[count];
            var hnd = GCHandle.Alloc(rdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.read(m_v0_utf8_dset, mem_type, H5S.ALL, H5S.ALL,
                H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);

            for (var i = 0; i < rdata.Length; ++i)
            {
                var len = 0;

                while (Marshal.ReadByte(rdata[i], len) != 0)
                {
                    ++len;
                }

                var buffer = new byte[len];
                Marshal.Copy(rdata[i], buffer, 0, buffer.Length);
                var s = Encoding.UTF8.GetString(buffer);

                Assert.IsTrue(s == ((string)m_utf8strings[i]));

                Assert.IsTrue(H5.free_memory(rdata[i]) >= 0);
            }

            Assert.IsTrue(H5D.read(m_v2_utf8_dset, mem_type, H5S.ALL, H5S.ALL,
                H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);

            for (var i = 0; i < rdata.Length; ++i)
            {
                var len = 0;

                while (Marshal.ReadByte(rdata[i], len) != 0)
                {
                    ++len;
                }

                var buffer = new byte[len];
                Marshal.Copy(rdata[i], buffer, 0, buffer.Length);
                var s = Encoding.UTF8.GetString(buffer);

                Assert.IsTrue(s == ((string)m_utf8strings[i]));

                Assert.IsTrue(H5.free_memory(rdata[i]) >= 0);
            }

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Dvlen_get_buf_size</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dvlen_get_buf_sizeTest1()
        {
            // write a VLEN dataset

            var vlen = H5T.vlen_create(H5T.NATIVE_INT);

            Assert.IsTrue(vlen >= 0);

            hsize_t[] dims = { 10 };
            var space = H5S.create_simple(1, dims, null);

            Assert.IsTrue(space >= 0);

            var dset = H5D.create(m_v0_test_file, "vlen", vlen, space);

            Assert.IsTrue(space >= 0);
            var dset1 = H5D.create(m_v2_test_file, "vlen", vlen, space);

            Assert.IsTrue(space >= 0);

            var wdata = new H5T.hvl_t[dims[0]];
            var whndl = new GCHandle[wdata.Length];
            var jagged = new int[dims[0]][];

            for (var i = 0; i < wdata.Length; ++i)
            {
                jagged[i] = new int[i + 1];
                whndl[i] = GCHandle.Alloc(jagged[i], GCHandleType.Pinned);
                wdata[i].len = new IntPtr(i + 1);
                wdata[i].p = whndl[i].AddrOfPinnedObject();
            }

            var wdata_hndl = GCHandle.Alloc(wdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dset, vlen, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                wdata_hndl.AddrOfPinnedObject()) >= 0);
            Assert.IsTrue(H5D.write(dset1, vlen, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                wdata_hndl.AddrOfPinnedObject()) >= 0);
            wdata_hndl.Free();

            for (var i = 0; i < wdata.Length; ++i)
            {
                whndl[i].Free();
            }

            hsize_t size = 0;

            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(
                H5D.vlen_get_buf_size(dset, vlen, space, ref size) >= 0);
            Assert.IsTrue(size == 220);  // (1 + 2 + ... + 10) x sizeof(int)

            Assert.IsTrue(
                H5D.vlen_get_buf_size(dset1, vlen, space, ref size) >= 0);
            Assert.IsTrue(size == 220);  // (1 + 2 + ... + 10) x sizeof(int)

            Assert.IsTrue(H5D.close(dset1) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
            Assert.IsTrue(H5T.close(vlen) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dvlen_reclaim</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Dvlen_reclaimTest1()
        {
            // write a VLEN dataset

            var vlen = H5T.vlen_create(H5T.NATIVE_INT);

            Assert.IsTrue(vlen >= 0);

            hsize_t[] dims = { 10 };
            var space = H5S.create_simple(1, dims, null);

            Assert.IsTrue(space >= 0);

            var dset = H5D.create(m_v0_test_file, "vlen", vlen, space);

            Assert.IsTrue(dset >= 0);
            var dset1 = H5D.create(m_v2_test_file, "vlen", vlen, space);

            Assert.IsTrue(dset1 >= 0);

            var wdata = new H5T.hvl_t[dims[0]];
            var whndl = new GCHandle[wdata.Length];
            var jagged = new int[wdata.Length][];

            for (var i = 0; i < wdata.Length; ++i)
            {
                jagged[i] = new int[i + 1];
                whndl[i] = GCHandle.Alloc(jagged[i], GCHandleType.Pinned);
                wdata[i].len = new IntPtr(i + 1);
                wdata[i].p = whndl[i].AddrOfPinnedObject();
            }

            var wdata_hndl = GCHandle.Alloc(wdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dset, vlen, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                wdata_hndl.AddrOfPinnedObject()) >= 0);
            Assert.IsTrue(H5D.write(dset1, vlen, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                wdata_hndl.AddrOfPinnedObject()) >= 0);
            wdata_hndl.Free();

            for (var i = 0; i < wdata.Length; ++i)
            {
                whndl[i].Free();
            }

            // read it back

            var rdata = new H5T.hvl_t[dims[0]];
            var rdata_hndl = GCHandle.Alloc(rdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.read(dset, vlen, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                rdata_hndl.AddrOfPinnedObject()) >= 0);

            for (var i = 0; i < rdata.Length; ++i)
            {
                Assert.IsTrue(rdata[i].len.ToInt32() == i + 1);
            }

            Assert.IsTrue(H5D.vlen_reclaim(vlen, space, H5P.DEFAULT,
                rdata_hndl.AddrOfPinnedObject()) >= 0);

            Assert.IsTrue(H5D.read(dset1, vlen, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                rdata_hndl.AddrOfPinnedObject()) >= 0);

            for (var i = 0; i < rdata.Length; ++i)
            {
                Assert.IsTrue(rdata[i].len.ToInt32() == i + 1);
            }

            // reclaim the space
            Assert.IsTrue(H5D.vlen_reclaim(vlen, space, H5P.DEFAULT,
                rdata_hndl.AddrOfPinnedObject()) >= 0);

            rdata_hndl.Free();

            Assert.IsTrue(H5D.close(dset1) >= 0);
            Assert.IsTrue(H5D.close(dset) >= 0);
            Assert.IsTrue(H5T.close(vlen) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dwrite</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5DwriteTest1()
        {
            var utf8string
                                                                = "Γαζέες καὶ μυρτιὲς δὲν θὰ βρῶ πιὰ στὸ χρυσαφὶ ξέφωτο";
            var wdata = Encoding.UTF8.GetBytes(utf8string);

            var dtype = H5T.create(H5T.class_t.STRING,
                new IntPtr(wdata.Length));

            Assert.IsTrue(H5T.set_cset(dtype, H5T.cset_t.UTF8) >= 0);
            Assert.IsTrue(H5T.set_strpad(dtype, H5T.str_t.SPACEPAD) >= 0);

            var dset_v0 = H5D.create(m_v0_test_file, "dset", dtype,
                m_space_scalar);

            Assert.IsTrue(dset_v0 >= 0);

            var dset_v2 = H5D.create(m_v2_test_file, "dset", dtype,
                m_space_scalar);

            Assert.IsTrue(dset_v2 >= 0);

            var hnd = GCHandle.Alloc(wdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dset_v0, dtype, H5S.ALL,
                H5S.ALL, H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);
            Assert.IsTrue(H5D.write(dset_v2, dtype, H5S.ALL,
                H5S.ALL, H5P.DEFAULT, hnd.AddrOfPinnedObject()) >= 0);
            hnd.Free();

            Assert.IsTrue(H5T.close(dtype) >= 0);
            Assert.IsTrue(H5D.close(dset_v2) >= 0);
            Assert.IsTrue(H5D.close(dset_v0) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Dwrite</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5DwriteTest2()
        {
            var utf8strings = new ArrayList()
            { "Ελληνικά", "日本語", "العربية" };

            var dtype = H5T.create(H5T.class_t.STRING, H5T.VARIABLE);

            Assert.IsTrue(H5T.set_cset(dtype, H5T.cset_t.UTF8) >= 0);
            Assert.IsTrue(H5T.set_strpad(dtype, H5T.str_t.SPACEPAD) >= 0);

            var dspace = H5S.create_simple(1,
                new hsize_t[] { (hsize_t)utf8strings.Count }, null);

            var dset = H5D.create(m_v0_test_file, "dset", dtype, dspace);

            Assert.IsTrue(dset >= 0);

            var hnds = new GCHandle[utf8strings.Count];
            var wdata = new IntPtr[utf8strings.Count];

            for (var i = 0; i < utf8strings.Count; ++i)
            {
                hnds[i] = GCHandle.Alloc(
                    Encoding.UTF8.GetBytes((string)utf8strings[i] + "\0"),
                            GCHandleType.Pinned);
                wdata[i] = hnds[i].AddrOfPinnedObject();
            }

            var hnd = GCHandle.Alloc(wdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dset, dtype, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                hnd.AddrOfPinnedObject()) >= 0);
            hnd.Free();

            for (var i = 0; i < utf8strings.Count; ++i)
            {
                hnds[i].Free();
            }

            Assert.IsTrue(H5D.close(dset) >= 0);
            Assert.IsTrue(H5S.close(dspace) >= 0);
            Assert.IsTrue(H5T.close(dtype) >= 0);
        }
    }
}
