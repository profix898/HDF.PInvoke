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
        /// Exercises the native <c>H5Sclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5ScloseTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5ScloseTest2()
        {
            Assert.IsFalse(H5S.close(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Scopy</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5ScopyTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            var clone = H5S.copy(space);

            Assert.IsTrue(clone > 0);
            Assert.IsTrue(H5S.close(clone) >= 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Scopy</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5ScopyTest2()
        {
            Assert.IsFalse(H5S.copy(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5ScreateTest1()
        {
            var space = H5S.create(H5S.class_t.NULL);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);

            space = H5S.create(H5S.class_t.SCALAR);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);

            space = H5S.create(H5S.class_t.SIMPLE);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5ScreateTest2()
        {
            Assert.IsFalse(H5S.create(H5S.class_t.NO_CLASS) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate_simple</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Screate_simpleTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate_simple</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Screate_simpleTest2()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate_simple</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Screate_simpleTest3()
        {
            hsize_t[] dims = { 1, 2, 3, 0 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate_simple</c> operation in scenario 4.
        /// </summary>
        [TestMethod]
        public void H5Screate_simpleTest4()
        {
            hsize_t[] dims = { 1, 2, 3 };
            hsize_t[] max_dims = { H5S.UNLIMITED, H5S.UNLIMITED, H5S.UNLIMITED };
            var space = H5S.create_simple(dims.Length, dims, max_dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Screate_simple</c> operation in scenario 5.
        /// </summary>
        [TestMethod]
        public void H5Screate_simpleTest5()
        {
            hsize_t[] dims = { 1, 2, 3, 0 };
            hsize_t[] max_dims = { 1, H5S.UNLIMITED, 3, 0 };
            var space = H5S.create_simple(dims.Length, dims, max_dims);

            Assert.IsTrue(space > 0);
            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sdecode</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5SdecodeTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);

            var nalloc = new IntPtr();

            Assert.IsTrue(H5S.encode(space, null, ref nalloc) >= 0);

            var buf = new byte[nalloc.ToInt32()];

            Assert.IsTrue(H5S.encode(space, buf, ref nalloc) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);

            space = H5S.decode(buf);

            Assert.IsTrue(space >= 0);

            Assert.IsTrue(H5S.get_simple_extent_ndims(space) == dims.Length);
            var tdims = new hsize_t[dims.Length];

            Assert.IsTrue(
                H5S.get_simple_extent_dims(space, tdims, null) == dims.Length);

            for (var i = 0; i < dims.Length; ++i)
            {
                Assert.IsTrue(tdims[i] == dims[i]);
            }

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sdecode</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5SdecodeTest2()
        {
            Assert.IsFalse(H5S.decode(null) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sencode</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5SencodeTest1()
        {
            hsize_t[] dims = { 1, 2, 3 };
            var space = H5S.create_simple(dims.Length, dims, dims);

            Assert.IsTrue(space > 0);

            var nalloc = new IntPtr();

            Assert.IsTrue(H5S.encode(space, null, ref nalloc) >= 0);

            var buf = new byte[nalloc.ToInt32()];

            Assert.IsTrue(H5S.encode(space, buf, ref nalloc) >= 0);

            Assert.IsTrue(H5S.close(space) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Sencode</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5SencodeTest2()
        {
            var nalloc = IntPtr.Zero;

            Assert.IsFalse(H5S.encode(Utilities.InvalidId,
                null, ref nalloc) >= 0);
        }
    }
}
