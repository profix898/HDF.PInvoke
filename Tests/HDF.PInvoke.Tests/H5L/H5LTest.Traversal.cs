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
        /// Exercises the native <c>H5Literate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5LiterateTest1()
        {
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v0_test_file, "A", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v0_test_file, "B", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v0_test_file, "C", m_lcpl) >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5LTest.cs
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.iterate(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v2_test_file, "A", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v2_test_file, "B", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v2_test_file, "C", m_lcpl) >= 0);

            n = 0;

            Assert.IsTrue(H5L.iterate(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 6 (3 + 3) elements in the array list
            Assert.IsTrue(al.Count == 6);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Literate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5LiterateTest2()
        {
            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsFalse(
                H5L.iterate(Utilities.InvalidId,
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n,
                cb, op_data) >= 0);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Literate</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5LiterateTest3()
        {
            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(H5L.create_soft(
                    Encoding.ASCII.GetBytes("this/is/a/soft/link" + "\0"),
                            m_v0_test_file, Encoding.UTF8.GetBytes(m_utf8strings[i] + "\0"),
                            m_lcpl_utf8) >= 0);

                Assert.IsTrue(H5L.create_soft(
                    Encoding.ASCII.GetBytes("this/is/a/soft/link" + "\0"),
                    m_v2_test_file, Encoding.UTF8.GetBytes(m_utf8strings[i] + "\0"),
                    m_lcpl_utf8) >= 0);
            }

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5LTest.cs
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.iterate(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);
            Assert.IsTrue(al.Count == m_utf8strings.Length);

            n = 0;

            Assert.IsTrue(H5L.iterate(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);
            Assert.IsTrue(al.Count == 2 * m_utf8strings.Length);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Literate_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Literate_by_nameTest1()
        {
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v0_test_file, "/A/A", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v0_test_file, "/A/B", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v0_test_file, "/A/C", m_lcpl) >= 0);

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5LTest.cs
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(
                H5L.iterate_by_name(m_v0_test_file, "A", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v2_test_file, "A/A", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v2_test_file, "A/B", m_lcpl) >= 0);
            Assert.IsTrue(H5L.create_soft("this/is/a/soft/link",
                m_v2_test_file, "A/C", m_lcpl) >= 0);

            n = 0;

            Assert.IsTrue(
                H5L.iterate_by_name(m_v2_test_file, "A", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);

            // we should have 6 (3 + 3) elements in the array list
            Assert.IsTrue(al.Count == 6);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Literate_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Literate_by_nameTest2()
        {
            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5ATest.cs
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsFalse(
                H5L.iterate_by_name(Utilities.InvalidId, "A",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, ref n,
                cb, op_data) >= 0);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Literate_by_name</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Literate_by_nameTest3()
        {
            for (var i = 0; i < m_utf8strings.Length; ++i)
            {
                Assert.IsTrue(H5L.create_soft(
                    Encoding.ASCII.GetBytes("this/is/a/soft/link" + "\0"),
                            m_v0_test_file, Encoding.UTF8.GetBytes(String.Join("/",
                            "A", m_utf8strings[i]) + "\0"),
                            m_lcpl_utf8) >= 0);

                Assert.IsTrue(H5L.create_soft(
                    Encoding.ASCII.GetBytes("this/is/a/soft/link" + "\0"),
                    m_v2_test_file, Encoding.UTF8.GetBytes(String.Join("/",
                    "A", m_utf8strings[i]) + "\0"),
                    m_lcpl_utf8) >= 0);
            }

            var al = new ArrayList();
            var hnd = GCHandle.Alloc(al);
            var op_data = (IntPtr)hnd;
            hsize_t n = 0;

            // the callback is defined in H5LTest.cs
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.iterate_by_name(m_v0_test_file,
                Encoding.ASCII.GetBytes("A" + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);
            Assert.IsTrue(al.Count == m_utf8strings.Length);

            n = 0;

            Assert.IsTrue(H5L.iterate_by_name(m_v2_test_file,
                Encoding.ASCII.GetBytes("A" + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, ref n, cb, op_data) >= 0);
            Assert.IsTrue(al.Count == 2 * m_utf8strings.Length);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Lvisit</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5LvisitTest1()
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
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.visit(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 5 elements in the array list
            Assert.IsTrue(al.Count == 5);

            Assert.IsTrue(H5L.visit(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 10 (5 + 5) elements in the array list
            Assert.IsTrue(al.Count == 10);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Lvisit</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5LvisitTest2()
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
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.visit(m_v0_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 5 elements in the array list
            Assert.IsTrue(al.Count == 5);

            Assert.IsTrue(H5L.visit(m_v2_test_file, H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 10 (5 + 5) elements in the array list
            Assert.IsTrue(al.Count == 10);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Lvisit_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Lvisit_by_nameTest1()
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
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.visit_by_name(m_v0_test_file, "A",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 3 elements in the array list
            Assert.IsTrue(al.Count == 3);

            Assert.IsTrue(H5L.visit_by_name(m_v2_test_file, "A",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 6 (3 + 3) elements in the array list
            Assert.IsTrue(al.Count == 6);

            hnd.Free();
        }

        /// <summary>
        /// Exercises the native <c>H5Lvisit_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Lvisit_by_nameTest2()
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
            H5L.iterate_t cb = DelegateMethod;

            Assert.IsTrue(H5L.visit_by_name(m_v0_test_file,
                Encoding.UTF8.GetBytes(m_utf8strings[0] + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 4 elements in the array list
            Assert.IsTrue(al.Count == 4);

            Assert.IsTrue(H5L.visit_by_name(m_v2_test_file,
                Encoding.UTF8.GetBytes(m_utf8strings[0] + "\0"), H5.index_t.NAME,
                H5.iter_order_t.NATIVE, cb, op_data) >= 0);

            // we should have 8 (4 + 4) elements in the array list
            Assert.IsTrue(al.Count == 8);

            hnd.Free();
        }
    }
}
