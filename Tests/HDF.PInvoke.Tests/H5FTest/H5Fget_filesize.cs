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
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    /// <summary>
    /// Groups regression checks for the H5F API.
    /// </summary>
    public partial class H5FTest
    {
        /// <summary>
        /// Exercises the native <c>H5Fget_filesize</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_filesizeTest1()
        {
            hsize_t size = 0;

            Assert.IsTrue(H5F.get_filesize(m_v0_class_file, ref size) >= 0);
            Assert.IsTrue(H5F.get_filesize(m_v2_class_file, ref size) >= 0);
            Assert.IsTrue(H5F.get_filesize(m_v0_test_file, ref size) >= 0);

            // the next two are "empty" and have a predictable size
            Assert.IsTrue(size == 65536, String.Format("File size: {0}", size));
            Assert.IsTrue(H5F.get_filesize(m_v2_test_file, ref size) >= 0);
            Assert.IsTrue(size == 65536, String.Format("File size: {0}", size));
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_filesize</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_filesizeTest2()
        {
            hsize_t size = 0;

            Assert.IsFalse(H5F.get_filesize(Utilities.RandomInvalidHandle(),
                ref size) >= 0);
        }
    }
}
