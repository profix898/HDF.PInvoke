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
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5STest
    {
        /// <summary>
        /// Exercises the native <c>H5Sextent_copy</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sextent_copyTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            var space1 = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space1 > 0);
            Assert.IsTrue(H5S.extent_copy(space1, space) >= 0);
            Assert.IsTrue(H5S.is_simple(space1) > 0);
            Assert.IsTrue(H5S.close(space1) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sextent_copy</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sextent_copyTest2()
        {
            Assert.IsFalse(H5S.extent_copy(Utilities.InvalidId,
                Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sextent_equal</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sextent_equalTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            var space1 = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space1 > 0);
            Assert.IsTrue(H5S.extent_equal(space1, space) == 0);
            Assert.IsTrue(H5S.extent_copy(space1, space) >= 0);
            Assert.IsTrue(H5S.extent_equal(space1, space) > 0);
            Assert.IsTrue(H5S.close(space1) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sextent_equal</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sextent_equalTest2()
        {
            Assert.IsFalse(H5S.extent_equal(Utilities.InvalidId,
                Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_dims</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_dimsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            hid_t space = -1;
            var dims_out = new hsize_t[3];

            space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(
                H5S.get_simple_extent_dims(space, (ulong[])null, null) == 3);

            Assert.IsTrue(
                H5S.get_simple_extent_dims(space, dims_out, null) == 3);

            Assert.IsTrue(dims_out[2] == 3);

            Assert.IsTrue(
                H5S.get_simple_extent_dims(space, null, dims_out) == 3);

            Assert.IsTrue(dims_out[0] == 1);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_dims</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_dimsTest2()
        {
            hsize_t[] dims = { 1, 2, 3 };
            hsize_t[] max_dims = { H5S.UNLIMITED, H5S.UNLIMITED, H5S.UNLIMITED };
            hid_t space = -1;
            var dims_out = new hsize_t[3];

            space = H5S.create_simple(dims.Length, dims, max_dims);

            Assert.IsTrue(
            H5S.get_simple_extent_dims(space, (ulong[])null, null) == 3);

            Assert.IsTrue(
                H5S.get_simple_extent_dims(space, dims_out, null) == 3);
            Assert.IsTrue(dims_out[0] == 1);

            Assert.IsTrue(
                H5S.get_simple_extent_dims(space, null, dims_out) == 3);
            Assert.IsTrue(dims_out[0] == H5S.UNLIMITED);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_ndims</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_ndimsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.get_simple_extent_ndims(space) == 3);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_ndims</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_ndimsTest2()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.get_simple_extent_ndims(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_ndims</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_ndimsTest3()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.get_simple_extent_ndims(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_ndims</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_ndimsTest4()
        {
            Assert.IsFalse(
                H5S.get_simple_extent_ndims(Utilities.InvalidId)
                                                                >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_npoints</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_npointsTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.get_simple_extent_npoints(space) == 6);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_npoints</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_npointsTest2()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.get_simple_extent_npoints(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_npoints</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_npointsTest3()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.get_simple_extent_npoints(space) == 1);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_npoints</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_npointsTest4()
        {
            Assert.IsFalse(
                H5S.get_simple_extent_npoints(Utilities.InvalidId)
                                                                >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_type</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_typeTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(
                H5S.get_simple_extent_type(space) == H5S.class_t.SIMPLE);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_type</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_typeTest2()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(
                H5S.get_simple_extent_type(space) == H5S.class_t.NULL);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_type</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_typeTest3()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(
                H5S.get_simple_extent_type(space) == H5S.class_t.SCALAR);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sget_simple_extent_type</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sget_simple_extent_typeTest4()
        {
            Assert.IsTrue(
                H5S.get_simple_extent_type(Utilities.InvalidId)
                                                                == H5S.class_t.NO_CLASS);
        }

        /// <summary>
        /// Exercises the native <c>H5Sis_simple</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sis_simpleTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.is_simple(space) > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sis_simple</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sis_simpleTest2()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.is_simple(space) == 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sis_simple</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Sis_simpleTest3()
        {
            var space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space >= 0);
            Assert.IsTrue(H5S.is_simple(space) > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sis_simple</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Sis_simpleTest4()
        {
            Assert.IsFalse(
                H5S.is_simple(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sset_extent_none</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sset_extent_noneTest1()
        {
            hsize_t[] dims = { 10, 20, 30 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.set_extent_none(space) >= 0);
            Assert.IsTrue(
                H5S.get_simple_extent_type(space) == H5S.class_t.NULL);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sset_extent_none</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sset_extent_noneTest2()
        {
            Assert.IsFalse(
                H5S.set_extent_none(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sset_extent_simple</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Sset_extent_simpleTest1()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space > 0);

            hsize_t[] dims = { 10, 20, 30 };

            Assert.IsTrue(
                H5S.set_extent_simple(space, 3, dims, null) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sset_extent_simple</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Sset_extent_simpleTest2()
        {
            Assert.IsFalse(
                H5S.set_extent_simple(Utilities.InvalidId, 3, null,
                            null) >= 0);
        }
    }
}
