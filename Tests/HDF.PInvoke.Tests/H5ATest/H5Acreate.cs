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

namespace UnitTests
{
    /// <summary>
    /// Groups regression checks for the H5A API.
    /// </summary>
    public partial class H5ATest
    {
        /// <summary>
        /// Exercises the native <c>H5Acreate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AcreateTest1()
        {
            var att = H5A.create(m_v0_class_file, "NA", H5T.IEEE_F32BE,
                                                                m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "NA", H5T.IEEE_F32BE,
               m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_class_file, "SA", H5T.IEEE_F32BE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "SA", H5T.IEEE_F32BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Acreate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AcreateTest2()
        {
            Assert.IsFalse(
                                                                H5A.create(Utilities.RandomInvalidHandle(), "A",
                                                                H5T.IEEE_F32BE, m_space_null) >= 0);
            Assert.IsFalse(
                H5A.create(m_v0_test_file, "A",
                Utilities.RandomInvalidHandle(), m_space_null) >= 0);
            Assert.IsFalse(
                H5A.create(m_v2_test_file, "A",
                H5T.IEEE_F32BE, Utilities.RandomInvalidHandle()) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Acreate</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5AcreateTest3()
        {
            var otype = H5T.create(H5T.class_t.OPAQUE,
                                                                new IntPtr(1024 * 1024));

            Assert.IsTrue(otype >= 0);

            // the 1.8 version of the file format supports large attributes
            var att = H5A.create(m_v2_test_file, "large attribute", otype,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            // the older version does not
            att = H5A.create(m_v0_test_file, "large attribute", otype,
                m_space_scalar);

            Assert.IsFalse(att >= 0);

            Assert.IsTrue(H5T.close(otype) >= 0);
        }
    }
}
