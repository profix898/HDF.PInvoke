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
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;

namespace UnitTests
{
    /// <summary>
    /// Groups regression checks for the H5SWMR API.
    /// </summary>
    public partial class H5SWMRTest
    {
        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_log_options</c> operation in scenario SWMR1.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_log_optionsTestSWMR1()
        {
            var fapl = H5P.create(H5P.FILE_ACCESS);

            Assert.IsTrue(fapl >= 0);

            hbool_t is_enabled = 1;
            var location = "mdc.log";
            hbool_t start_on_access = 0;

            Assert.IsTrue(
                H5P.set_mdc_log_options(fapl, is_enabled, location,
                start_on_access) >= 0);

            var query = new IntPtr(-1);
            Assert.IsTrue(H5P.get_mdc_log_options(fapl, ref is_enabled, null, ref query, ref start_on_access) >= 0);
            Assert.IsTrue(query.ToInt64() > 0);

            var sb = new StringBuilder(8);
            var invalid = new IntPtr(-1);
            is_enabled = start_on_access = 77;
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_mdc_log_options(fapl, ref is_enabled, sb, ref invalid, ref start_on_access));
            Assert.AreEqual((byte)77, is_enabled);
            Assert.AreEqual((byte)77, start_on_access);
            var size = new IntPtr();

            Assert.IsTrue(
                H5P.get_mdc_log_options(fapl, ref is_enabled, sb, ref size,
                ref start_on_access) >= 0);

            Assert.IsTrue(H5P.close(fapl) >= 0);
        }
    }
}
