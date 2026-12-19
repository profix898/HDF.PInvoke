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
using hssize_t = System.Int64;

namespace UnitTests
{
    public partial class H5STest
    {
        /// <summary>
        /// Exercises the native <c>H5Soffset_simple</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Soffset_simpleTest1()
        {
            hsize_t[] dims = { 10, 10 };
            var space = H5S.create_simple(dims.Length, dims, null);

            Assert.IsTrue(space > 0);

            hsize_t[] start = { 0, 0 };
            hsize_t[] count = { 1, 1 };
            hsize_t[] block = { 2, 3 };

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.SET, start, null,
                count, block) >= 0);

            hssize_t[] offset = { 0, 0 };

            Assert.IsTrue(H5S.offset_simple(space, offset) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Soffset_simple</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Soffset_simpleTest2()
        {
            Assert.IsFalse(
                H5S.offset_simple(Utilities.InvalidId, null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_all</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sselect_allTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, null);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 6);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_all</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sselect_allTest2()
        {
            Assert.IsFalse(
                H5S.select_all(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_all</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sselect_allTest3()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_all</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sselect_allTest4()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_all(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 1);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_elements</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sselect_elementsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] sel = { 0, 1, 2 };

            Assert.IsTrue(
                H5S.select_elements(space, H5S.seloper_t.SET, new IntPtr(1),
                sel) >= 0);
            Assert.IsTrue(H5S.get_select_elem_npoints(space) == 1);

            sel[1] = 0;

            Assert.IsTrue(
                H5S.select_elements(space, H5S.seloper_t.APPEND, new IntPtr(1),
                sel) >= 0);
            Assert.IsTrue(H5S.get_select_elem_npoints(space) == 2);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_elements</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sselect_elementsTest2()
        {
            Assert.IsFalse(
                H5S.select_elements(Utilities.InvalidId,
                            H5S.seloper_t.SET, IntPtr.Zero, null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_hyperslab</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sselect_hyperslabTest1()
        {
            hsize_t[] dims = { 10, 20, 30 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] start = { 0, 0, 0 };
            hsize_t[] count = { 1, 1, 1 };
            hsize_t[] block = { 1, 2, 3 };

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.SET, start, null,
                count, block) >= 0);
            Assert.IsTrue(H5S.get_select_hyper_nblocks(space) == 1);

            start[1] = 5;

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.OR, start, null,
                count, block) >= 0);
            Assert.IsTrue(H5S.get_select_hyper_nblocks(space) == 2);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_hyperslab</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sselect_hyperslabTest2()
        {
            Assert.IsFalse(
                H5S.select_hyperslab(Utilities.InvalidId,
                            H5S.seloper_t.SET, (ulong[])null, null, null, null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_none</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sselect_noneTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, null);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_none(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_none</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sselect_noneTest2()
        {
            Assert.IsFalse(
                H5S.select_all(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_none</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sselect_noneTest3()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_none(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_none</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sselect_noneTest4()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.select_none(space) >= 0);
            Assert.IsTrue(H5S.get_select_npoints(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_valid</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sselect_validTest1()
        {
            hsize_t[] dims = { 10, 20, 30 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            hsize_t[] start = { 0, 0, 0 };
            hsize_t[] count = { 1, 1, 1 };
            hsize_t[] block = { 1, 2, 3 };

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.SET, start, null,
                count, block) >= 0);
            Assert.IsTrue(H5S.select_valid(space) > 0);

            start[1] = 50;

            Assert.IsTrue(
                H5S.select_hyperslab(space, H5S.seloper_t.OR, start, null,
                count, block) >= 0);
            Assert.IsTrue(H5S.select_valid(space) == 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sselect_valid</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sselect_validTest2()
        {
            Assert.IsFalse(
                H5S.select_valid(Utilities.InvalidId) >= 0);
        }
    }
}
