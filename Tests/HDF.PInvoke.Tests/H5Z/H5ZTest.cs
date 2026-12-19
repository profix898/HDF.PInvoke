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
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>Exercises the H5Z API against the native library.</summary>
    [TestClass]
    [TestCategory("H5Z")]
    public class H5ZTest
    {
        /// <summary>
        /// Creates fresh native resources for the current test.
        /// </summary>
        [TestInitialize]
        public void Init()
        {
            Utilities.DisableErrorPrinting();
        }

        /// <summary>
        /// Closes and removes the native resources created for the current test.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
        }

        /// <summary>
        /// Closes and removes the native resources shared by this test fixture.
        /// </summary>
        [ClassCleanup]
        public static void ClassCleanup()
        {
        }

        /// <summary>
        /// Exercises the native <c>H5Zfilter_avail</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Zfilter_availTest1()
        {
            Assert.IsTrue(H5Z.filter_avail(H5Z.filter_t.DEFLATE) > 0);
            Assert.IsFalse(H5Z.filter_avail(H5Z.filter_t.ERROR) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Zget_filter_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Zget_filter_infoTest1()
        {
            uint filter_config = 0;

            Assert.IsTrue(H5Z.get_filter_info(H5Z.filter_t.DEFLATE,
                ref filter_config) >= 0);
            Assert.IsTrue((filter_config & H5Z.CONFIG_ENCODE_ENABLED) == 1);
            Assert.IsTrue((filter_config & H5Z.CONFIG_DECODE_ENABLED) == 2);
        }
    }
}
