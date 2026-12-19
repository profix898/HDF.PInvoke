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
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5STest
    {
        /// <summary>
        /// Exercises the native <c>H5Sget_select_bounds</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_boundsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);

            var start = new hsize_t[dims.Length];
            var stop = new hsize_t[dims.Length];

            Assert.IsTrue(H5S.get_select_bounds(space, start, stop) >= 0);

            for (var i = 0; i < dims.Length; ++i)
            {
                Assert.IsTrue(start[i] == 0);
                Assert.IsTrue(stop[i] == dims[i] - 1);
            }

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_bounds</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_boundsTest2()
        {
            Assert.IsFalse(
                H5S.get_select_bounds(Utilities.InvalidId, null,
                            null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_elem_npoints</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_elem_npointsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] sel = { 0, 1, 2 };

            Assert.IsTrue(
                H5S.select_elements(space, H5S.seloper_t.SET, new IntPtr(1),
                sel) >= 0);
            Assert.IsTrue(H5S.get_select_elem_npoints(space) == 1);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_elem_npoints</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_elem_npointsTest2()
        {
            Assert.IsFalse(
                H5S.get_select_elem_npoints(Utilities.InvalidId)
                                                                >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_elem_pointlist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_elem_pointlistTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] sel = { 0, 1, 2, 0, 2, 2 };

            Assert.IsTrue(
                H5S.select_elements(space, H5S.seloper_t.SET, new IntPtr(2),
                sel) >= 0);
            var buf = new hsize_t[sel.Length];

            Assert.IsTrue(H5S.get_select_elem_pointlist(space, 0, 2, buf) >= 0);

            for (var i = 0; i < buf.Length; ++i)
            {
                Assert.IsTrue(sel[i] == buf[i]);
            }

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_elem_pointlist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_elem_pointlistTest2()
        {
            Assert.IsFalse(
                H5S.get_select_elem_pointlist(Utilities.InvalidId,
                            0, 0, null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_hyper_blocklist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_hyper_blocklistTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] start = { 0, 0, 0 };
            hsize_t[] count = { 1, 1, 1 };
            hsize_t[] block = { 1, 2, 3 };

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.SET, start, null,
                count, block) >= 0);
            Assert.IsTrue(H5S.get_select_hyper_nblocks(space) == 1);

            var buf = new hsize_t[2 * dims.Length];

            Assert.IsTrue(
                H5S.get_select_hyper_blocklist(space, 0, 1, buf) >= 0);

            for (var i = 0; i < dims.Length; ++i)
            {
                Assert.AreEqual(0UL, buf[i]);
                Assert.AreEqual(dims[i] - 1, buf[i + dims.Length]);
            }

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_hyper_blocklist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_hyper_blocklistTest2()
        {
            Assert.IsFalse(
                H5S.get_select_hyper_blocklist(Utilities.InvalidId,
                            0, 0, null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_hyper_nblocks</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_hyper_nblocksTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] start = { 0, 0, 0 };
            hsize_t[] count = { 1, 1, 1 };
            hsize_t[] block = { 1, 2, 3 };

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.SET, start, null,
                count, block) >= 0);
            Assert.IsTrue(H5S.get_select_hyper_nblocks(space) == 1);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_hyper_nblocks</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_hyper_nblocksTest2()
        {
            Assert.IsFalse(
                H5S.get_select_hyper_nblocks(Utilities.InvalidId)
                                                                >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_npoints</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_npointsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 6);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_npoints</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_npointsTest2()
        {
            Assert.IsFalse(
                H5S.get_select_npoints(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_npoints</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_npointsTest3()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_npoints</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_npointsTest4()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 1);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_type</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_typeTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] sel = { 0, 1, 2 };

            Assert.IsTrue(
                H5S.select_elements(space, H5S.seloper_t.SET, new IntPtr(1),
                sel) >= 0);
            Assert.IsTrue(
                H5S.get_select_type(space) == H5S.sel_type.POINTS);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_type</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_typeTest2()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] start = { 0, 0, 0 };
            hsize_t[] count = { 1, 1, 1 };
            hsize_t[] block = { 1, 2, 3 };

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.SET, start, null,
                count, block) >= 0);
            Assert.IsTrue(
                H5S.get_select_type(space) == H5S.sel_type.HYPERSLABS);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_type</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_typeTest3()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(
                H5S.get_select_type(space) == H5S.sel_type.ALL);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_select_type</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sget_select_typeTest4()
        {
            Assert.IsTrue(
                H5S.get_select_type(Utilities.InvalidId)
                                                                == H5S.sel_type.ERROR);
        }
    }
}
