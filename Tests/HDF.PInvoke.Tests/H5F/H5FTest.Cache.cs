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
using haddr_t = System.UInt64;
using hsize_t = System.UInt64;
using size_t = System.IntPtr;

namespace UnitTests
{
    public partial class H5FTest
    {
        /// <summary>
        /// Clears the external link cache for open files in both formats.
        /// </summary>
        [TestMethod]
        public void H5Fclear_elink_cacheTest1()
        {
            Assert.IsTrue(H5F.clear_elink_file_cache(m_v0_class_file) >= 0);
            Assert.IsTrue(H5F.clear_elink_file_cache(m_v2_class_file) >= 0);
            Assert.IsTrue(H5F.clear_elink_file_cache(m_v0_test_file) >= 0);
            Assert.IsTrue(H5F.clear_elink_file_cache(m_v2_test_file) >= 0);
        }

        /// <summary>
        /// Rejects an invalid file identifier when clearing the external link cache.
        /// </summary>
        [TestMethod]
        public void H5Fclear_elink_cacheTest2()
        {
            Assert.IsTrue(H5F.clear_elink_file_cache(Utilities.InvalidId) < 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_config</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_configTest1()
        {
            var conf = new H5AC.cache_config_t(
                H5AC.CURR_CACHE_CONFIG_VERSION);

            Assert.IsTrue(H5F.get_mdc_config(m_v0_class_file, ref conf) >= 0);
            Assert.IsTrue(H5F.get_mdc_config(m_v2_class_file, ref conf) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_config</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_configTest2()
        {
            var conf = new H5AC.cache_config_t();

            Assert.IsFalse(
                H5F.get_mdc_config(Utilities.InvalidId,
                ref conf) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_hit_rate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_hit_rateTest1()
        {
            var rate = 0.0;

            Assert.IsTrue(H5F.get_mdc_hit_rate(m_v0_class_file, ref rate) >= 0);
            Assert.IsTrue(H5F.get_mdc_hit_rate(m_v2_class_file, ref rate) >= 0);
            Assert.IsTrue(H5F.get_mdc_hit_rate(m_v0_test_file, ref rate) >= 0);
            Assert.IsTrue(H5F.get_mdc_hit_rate(m_v2_test_file, ref rate) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_hit_rate</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_hit_rateTest2()
        {
            var rate = 0.0;

            Assert.IsFalse(
                H5F.get_mdc_hit_rate(Utilities.InvalidId,
                ref rate) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_image_info</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_image_infoTest1()
        {
            haddr_t image_addr = 111;
            hsize_t image_size = 222;

            Assert.IsTrue(H5F.get_mdc_image_info(m_v2_class_file,
                ref image_addr,
                ref image_size) >= 0);
            Assert.IsTrue(image_addr == H5.HADDR_UNDEF);
            Assert.IsTrue(image_size == 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_size</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_sizeTest1()
        {
            size_t max_size = IntPtr.Zero, min_clean_size = IntPtr.Zero,
                cur_size = IntPtr.Zero;
            var cur_num_entries = 0;

            Assert.IsTrue(H5F.get_mdc_size(m_v0_class_file, ref max_size,
                ref min_clean_size, ref cur_size, ref cur_num_entries) >= 0);
            Assert.IsTrue(H5F.get_mdc_size(m_v2_class_file, ref max_size,
                ref min_clean_size, ref cur_size, ref cur_num_entries) >= 0);
            Assert.IsTrue(H5F.get_mdc_size(m_v0_test_file, ref max_size,
                ref min_clean_size, ref cur_size, ref cur_num_entries) >= 0);
            Assert.IsTrue(H5F.get_mdc_size(m_v2_test_file, ref max_size,
                ref min_clean_size, ref cur_size, ref cur_num_entries) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fget_mdc_size</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fget_mdc_sizeTest2()
        {
            size_t max_size = IntPtr.Zero, min_clean_size = IntPtr.Zero,
                cur_size = IntPtr.Zero;
            var cur_num_entries = 0;

            Assert.IsFalse(
                H5F.get_mdc_size(Utilities.InvalidId, ref max_size,
                ref min_clean_size, ref cur_size, ref cur_num_entries) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Freset_mdc_hit_rate_stats</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Freset_mdc_hit_rate_statsTest1()
        {
            Assert.IsTrue(
                H5F.reset_mdc_hit_rate_stats(m_v0_class_file) >= 0);
            Assert.IsTrue(
                H5F.reset_mdc_hit_rate_stats(m_v2_class_file) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Freset_mdc_hit_rate_stats</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Freset_mdc_hit_rate_statsTest2()
        {
            Assert.IsFalse(
                H5F.reset_mdc_hit_rate_stats(Utilities.InvalidId)
                                                                >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fset_mdc_config</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Fset_mdc_configTest1()
        {
            var conf = new H5AC.cache_config_t(
                H5AC.CURR_CACHE_CONFIG_VERSION);

            Assert.IsTrue(H5F.get_mdc_config(m_v0_class_file, ref conf) >= 0);
            Assert.IsTrue(H5F.set_mdc_config(m_v0_class_file, ref conf) >= 0);
            Assert.IsTrue(H5F.get_mdc_config(m_v2_class_file, ref conf) >= 0);
            Assert.IsTrue(H5F.set_mdc_config(m_v2_class_file, ref conf) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Fset_mdc_config</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Fset_mdc_configTest2()
        {
            var conf = new H5AC.cache_config_t(
                H5AC.CURR_CACHE_CONFIG_VERSION);

            Assert.IsFalse(
                H5F.set_mdc_config(Utilities.InvalidId,
                ref conf) >= 0);
        }
    }
}
