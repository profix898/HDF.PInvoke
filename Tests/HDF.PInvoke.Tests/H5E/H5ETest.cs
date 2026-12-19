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
using herr_t = System.Int32;
using hid_t = System.Int64;

namespace UnitTests
{
    /// <summary>Exercises the H5E API against the native library.</summary>
    [TestClass]
    [TestCategory("H5E")]
    public class H5ETest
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
        /// Exercises the native <c>H5Eauto_is_v2</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eauto_is_v2Test1()
        {
            var est = H5E.create_stack();

            Assert.IsTrue(est >= 0);
            uint version = 0;

            Assert.IsTrue(H5E.auto_is_v2(est, ref version) >= 0);
            Assert.IsTrue(version == 1);
            Assert.IsTrue(H5E.close_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eauto_is_v2</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Eauto_is_v2Test2()
        {
            uint version = 0;

            Assert.IsFalse(
                H5E.auto_is_v2(Utilities.InvalidId, ref version) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eclear</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5EclearTest1()
        {
            var est = H5E.create_stack();

            Assert.IsTrue(est >= 0);
            Assert.IsTrue(H5E.clear(est) >= 0);
            Assert.IsTrue(H5E.close_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eclear</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5EclearTest2()
        {
            Assert.IsFalse(H5E.clear(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eclose_stack</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eclose_stackTest1()
        {
            var est = H5E.create_stack();

            Assert.IsTrue(est >= 0);
            Assert.IsTrue(H5E.close_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eclose_stack</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Eclose_stackTest2()
        {
            Assert.IsFalse(
                H5E.close_stack(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ecreate_stack</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Ecreate_stackTest1()
        {
            var est = H5E.create_stack();

            Assert.IsTrue(est >= 0);
            Assert.IsTrue(H5E.close_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eget_auto</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eget_autoTest1()
        {
            H5E.auto_t cb = null;
            var client_data = IntPtr.Zero;

            Assert.IsTrue(
                H5E.get_auto(H5E.DEFAULT, ref cb, ref client_data) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eget_current_stack</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eget_current_stackTest1()
        {
            var est = H5E.get_current_stack();

            Assert.IsTrue(est >= 0);
            Assert.IsTrue(H5E.close_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eget_num</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eget_numTest1()
        {
            var est = H5E.get_current_stack();

            Assert.IsTrue(est >= 0);
            var size = H5E.get_num(est);

            Assert.IsTrue(size.ToInt32() >= 0);
            Assert.IsTrue(H5E.close_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eget_num</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Eget_numTest2()
        {
            Assert.IsFalse(
                H5E.get_num(Utilities.InvalidId).ToInt32() >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Epop</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5EpopTest1()
        {
            Assert.IsTrue(
                H5E.push(H5E.DEFAULT, "hello.c", "sqrt", 77, H5E.ERR_CLS,
                            H5E.NONE_MAJOR, H5E.NONE_MINOR, "Hello, World!") >= 0);
            Assert.IsTrue(
                H5E.push(H5E.DEFAULT, "hello.c", "sqr", 78, H5E.ERR_CLS,
                H5E.NONE_MAJOR, H5E.NONE_MINOR, "Hello, World!") >= 0);
            Assert.IsTrue(H5E.pop(H5E.DEFAULT, new IntPtr(2)) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Epop</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5EpopTest2()
        {
            Assert.IsFalse(
                H5E.pop(Utilities.InvalidId, IntPtr.Zero) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Epush</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5EpushTest1()
        {
            Assert.IsTrue(
                H5E.push(H5E.DEFAULT, "hello.c", "sqrt", 77, H5E.ERR_CLS,
                            H5E.NONE_MAJOR, H5E.NONE_MINOR, "Hello, World!") >= 0);
            Assert.IsTrue(
                H5E.get_num(H5E.DEFAULT).ToInt32() > 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Epush</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5EpushTest2()
        {
            Assert.IsFalse(
                H5E.push(Utilities.InvalidId, "hello.c", "sqrt",
                            77, H5E.ERR_CLS, H5E.NONE_MAJOR, H5E.NONE_MINOR,
                            "Hello, World!") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eset_auto</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eset_autoTest1()
        {
            H5E.auto_t cb = null;
            var client_data = IntPtr.Zero;

            Assert.IsTrue(
                H5E.set_auto(H5E.DEFAULT, cb, client_data) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eset_current_stack</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Eset_current_stackTest1()
        {
            var est = H5E.create_stack();

            Assert.IsTrue(est >= 0);
            Assert.IsTrue(H5E.set_current_stack(est) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Eset_current_stack</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Eset_current_stackTest2()
        {
            Assert.IsFalse(
                H5E.set_current_stack(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ewalk</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5EwalkTest1()
        {
            H5E.auto_t auto_cb = ErrorDelegateMethod;

            Assert.IsTrue(
                H5E.set_auto(H5E.DEFAULT, auto_cb, IntPtr.Zero) >= 0);

            H5E.walk_t walk_cb = WalkDelegateMethod;
            var client_data = IntPtr.Zero;

            Assert.IsTrue(
                H5E.walk(H5E.DEFAULT, H5E.direction_t.H5E_WALK_DOWNWARD,
                walk_cb, IntPtr.Zero) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Ewalk</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5EwalkTest2()
        {
            H5E.auto_t auto_cb = ErrorDelegateMethod;

            Assert.IsTrue(
                H5E.set_auto(H5E.DEFAULT, auto_cb, IntPtr.Zero) >= 0);

            H5E.walk_t walk_cb = WalkDelegateMethod;
            var client_data = IntPtr.Zero;

            Assert.IsTrue(
                H5E.push(H5E.DEFAULT, "hello.c", "sqrt", 77, H5E.ERR_CLS,
                H5E.NONE_MAJOR, H5E.NONE_MINOR, "Hello, World!") >= 0);

            Assert.IsTrue(
                H5E.push(H5E.DEFAULT, "hello.c", "sqr", 78, H5E.ERR_CLS,
                H5E.NONE_MAJOR, H5E.NONE_MINOR, "Hello, World!") >= 0);

            Assert.IsTrue(
                H5E.walk(H5E.DEFAULT, H5E.direction_t.H5E_WALK_DOWNWARD,
                walk_cb, IntPtr.Zero) >= 0);
        }

        /// <summary>
        /// Receives native error notifications for the error-stack callback tests.
        /// </summary>
        public herr_t ErrorDelegateMethod
            (
            hid_t estack,
            IntPtr client_data
            )
        {
            return 0;
        }

        /// <summary>
        /// Receives each error record while the test walks a native error stack.
        /// </summary>
        public herr_t WalkDelegateMethod
            (
            uint n,
            ref H5E.error_t err_desc,
            IntPtr client_data
            )
        {
            Assert.IsTrue(err_desc.line > 0);

            return 0;
        }
    }
}
