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

namespace UnitTests
{
    public partial class H5OTest
    {
        /// <summary>
        /// Exercises the native <c>H5Oget_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Oget_infoTest1()
        {
            var gid = H5G.create(m_v0_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            var info = new H5O.info_t();

            Assert.IsTrue(H5O.get_info(gid, ref info) >= 0);
            Assert.IsTrue(info.type == H5O.type_t.GROUP);

            Assert.IsTrue(H5G.close(gid) >= 0);

            gid = H5G.create(m_v2_test_file, "A/B/C", m_lcpl);

            Assert.IsTrue(gid >= 0);

            info = new H5O.info_t();

            Assert.IsTrue(H5O.get_info(gid, ref info) >= 0);
            Assert.IsTrue(info.type == H5O.type_t.GROUP);

            Assert.IsTrue(H5G.close(gid) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oget_info</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Oget_infoTest2()
        {
            var info = new H5O.info_t();

            Assert.IsFalse(
                H5O.get_info(Utilities.InvalidId, ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oget_info_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Oget_info_by_idxTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "AA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "AAA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "AAAA")) >= 0);

            var info = new H5O.info_t();

            Assert.IsTrue(H5O.get_info_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 2, ref info) >= 0);
            Assert.IsTrue(info.type == H5O.type_t.GROUP);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "AA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "AAA")) >= 0);
            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "AAAA")) >= 0);

            info = new H5O.info_t();

            Assert.IsTrue(H5O.get_info_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 2, ref info) >= 0);
            Assert.IsTrue(info.type == H5O.type_t.GROUP);
        }

        /// <summary>
        /// Exercises the native <c>H5Oget_info_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Oget_info_by_idxTest2()
        {
            var info = new H5O.info_t();

            Assert.IsFalse(
                H5O.get_info_by_idx(Utilities.InvalidId, "A",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 44, ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Oget_info_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Oget_info_by_nameTest1()
        {
            Assert.IsTrue(
                H5G.close(H5G.create(m_v0_test_file, "A/B/C", m_lcpl)) >= 0);

            var info = new H5O.info_t();

            Assert.IsTrue(
                H5O.get_info_by_name(m_v0_test_file, "A/B", ref info) >= 0);
            Assert.IsTrue(info.type == H5O.type_t.GROUP);

            Assert.IsTrue(
                H5G.close(H5G.create(m_v2_test_file, "A/B/C", m_lcpl)) >= 0);

            info = new H5O.info_t();

            Assert.IsTrue(
                H5O.get_info_by_name(m_v2_test_file, "A/B", ref info) >= 0);
            Assert.IsTrue(info.type == H5O.type_t.GROUP);
        }

        /// <summary>
        /// Exercises the native <c>H5Oget_info_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Oget_info_by_nameTest2()
        {
            var info = new H5O.info_t();

            Assert.IsFalse(
                H5O.get_info_by_name(Utilities.InvalidId, ".",
                ref info) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ovisit</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5OvisitTest1()
        {
            Assert.IsTrue(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file, "A/B/C/D", m_v0_test_file,
                "shortcut") >= 0);

            Assert.IsTrue(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v2_test_file, "A/B/C/D", m_v2_test_file,
                "shortcut") >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;

            // the callback is defined in H5LTest.cs
            H5O.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5O.visit(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 5 elements in the array list
            Assert.IsTrue(al.Count == 5);

            Assert.IsTrue(H5O.visit(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 10 (5 + 5) elements in the array list
            Assert.IsTrue(al.Count == 10);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Ovisit</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5OvisitTest2()
        {
            var path = String.Join("/", m_utf8strings);

            Assert.IsTrue(H5G.create(m_v0_test_file,
                Encoding.UTF8.GetBytes(path + "\0"), m_lcpl_utf8) >= 0);
            Assert.IsTrue(H5G.create(m_v2_test_file,
                Encoding.UTF8.GetBytes(path + "\0"), m_lcpl_utf8) >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;

            // the callback is defined in H5LTest.cs
            H5O.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5O.visit(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 6 elements in the array list
            Assert.IsTrue(al.Count == 6);

            Assert.IsTrue(H5O.visit(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 12 (6 + 6) elements in the array list
            Assert.IsTrue(al.Count == 12);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Ovisit_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Ovisit_by_nameTest1()
        {
            Assert.IsTrue(H5G.create(m_v0_test_file, "A/B/C/D", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v0_test_file, "A/B/C/D", m_v0_test_file,
                "shortcut") >= 0);

            Assert.IsTrue(H5G.create(m_v2_test_file, "A/B/C/D", m_lcpl) >= 0);
            Assert.IsTrue(
                H5L.create_hard(m_v2_test_file, "A/B/C/D", m_v2_test_file,
                "shortcut") >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;

            // the callback is defined in H5LTest.cs
            H5O.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5O.visit_by_name(m_v0_test_file, "A",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 4 elements in the array list
            Assert.IsTrue(al.Count == 4);

            Assert.IsTrue(H5O.visit_by_name(m_v2_test_file, "A",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 8 (4 + 4) elements in the array list
            Assert.IsTrue(al.Count == 8);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Ovisit_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Ovisit_by_nameTest2()
        {
            var path = String.Join("/", m_utf8strings);

            Assert.IsTrue(H5G.create(m_v0_test_file,
                Encoding.UTF8.GetBytes(path + "\0"), m_lcpl_utf8) >= 0);
            Assert.IsTrue(H5G.create(m_v2_test_file,
                Encoding.UTF8.GetBytes(path + "\0"), m_lcpl_utf8) >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;

            // the callback is defined in H5LTest.cs
            H5O.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5O.visit_by_name(m_v0_test_file,
                Encoding.UTF8.GetBytes(m_utf8strings[0] + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 5 elements in the array list
            Assert.IsTrue(al.Count == 5);

            Assert.IsTrue(H5O.visit_by_name(m_v2_test_file,
                Encoding.UTF8.GetBytes(m_utf8strings[0] + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 10 (5 + 5) elements in the array list
            Assert.IsTrue(al.Count == 10);

            hnd.Free();
        }
    }
}
