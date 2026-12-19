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
using System.Runtime.InteropServices;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    public partial class H5ATest
    {
        /// <summary>
        /// Exercises the native <c>H5Aread</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AreadTest1()
        {
            double[] x = { Math.PI };
            var buf = Marshal.AllocHGlobal(8);
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.read(att, H5T.IEEE_F64BE, buf) >= 0);
            Assert.IsTrue(H5A.read(att, H5T.NATIVE_DOUBLE, buf) >= 0);
            Marshal.Copy(buf, x, 0, 1);

            Assert.IsTrue(x[0] == 0.0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.read(att, H5T.IEEE_F64BE, buf) >= 0);
            Assert.IsTrue(H5A.read(att, H5T.NATIVE_DOUBLE, buf) >= 0);
            Marshal.Copy(buf, x, 0, 1);

            Assert.IsTrue(x[0] == 0.0);
            Assert.IsTrue(H5A.close(att) >= 0);

            Marshal.FreeHGlobal(buf);
        }

        /// <summary>
        /// Exercises the native <c>H5Aread</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AreadTest2()
        {
            Assert.IsFalse(
                H5A.read(Utilities.InvalidId,
                            Utilities.InvalidId, IntPtr.Zero) >= 0);
            Assert.IsFalse(
                H5A.read(Utilities.InvalidId,
                H5T.NATIVE_DOUBLE, IntPtr.Zero) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Awrite</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AwriteTest1()
        {
            double[] x = { Math.PI };
            var buf = Marshal.AllocHGlobal(8);
            Marshal.Copy(x, 0, buf, 1);

            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.write(att, H5T.NATIVE_DOUBLE, buf) >= 0);
            x[0] = 0.0;

            Assert.IsTrue(H5A.read(att, H5T.NATIVE_DOUBLE, buf) >= 0);
            Marshal.Copy(buf, x, 0, 1);

            Assert.IsTrue(x[0] == Math.PI);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.write(att, H5T.NATIVE_DOUBLE, buf) >= 0);
            x[0] = 0.0;

            Assert.IsTrue(H5A.read(att, H5T.NATIVE_DOUBLE, buf) >= 0);
            Marshal.Copy(buf, x, 0, 1);

            Assert.IsTrue(x[0] == Math.PI);
            Assert.IsTrue(H5A.close(att) >= 0);

            Marshal.FreeHGlobal(buf);
        }

        /// <summary>
        /// Exercises the native <c>H5Awrite</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AwriteTest2()
        {
            Assert.IsFalse(
                H5A.write(Utilities.InvalidId,
                            Utilities.InvalidId, IntPtr.Zero) >= 0);
            Assert.IsFalse(
                H5A.write(Utilities.InvalidId,
                H5T.NATIVE_DOUBLE, IntPtr.Zero) >= 0);
        }
    }
}
