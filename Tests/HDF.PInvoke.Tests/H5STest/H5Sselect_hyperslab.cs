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
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using hssize_t = System.Int64;

namespace UnitTests
{
    /// <summary>
    /// Groups regression checks for the H5S API.
    /// </summary>
    public partial class H5STest
    {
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
                                                                H5S.select_hyperslab(Utilities.RandomInvalidHandle(),
                                                                H5S.seloper_t.SET, (ulong[])null, null, null, null) >= 0);
        }
    }
}
