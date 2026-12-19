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
using hsize_t = System.UInt64;

namespace UnitTests
{
    public partial class H5ATest
    {
        /// <summary>
        /// Exercises the native <c>H5Aclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AcloseTest1()
        {
            var att = H5A.create(m_v0_class_file, "NAC", H5T.IEEE_F32BE,
                m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "NAC", H5T.IEEE_F32BE,
               m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_class_file, "SAC", H5T.IEEE_F32BE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "SAC", H5T.IEEE_F32BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AcloseTest2()
        {
            Assert.IsFalse(
                H5A.close(Utilities.InvalidId) >= 0);
        }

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
                H5A.create(Utilities.InvalidId, "A",
                            H5T.IEEE_F32BE, m_space_null) >= 0);
            Assert.IsFalse(
                H5A.create(m_v0_test_file, "A",
                Utilities.InvalidId, m_space_null) >= 0);
            Assert.IsFalse(
                H5A.create(m_v2_test_file, "A",
                H5T.IEEE_F32BE, Utilities.InvalidId) >= 0);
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

        /// <summary>
        /// Exercises the native <c>H5Acreate_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Acreate_by_nameTest1()
        {
            var att = H5A.create_by_name(m_v0_class_file, ".", "BNA",
                H5T.IEEE_F32BE, m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create_by_name(m_v2_class_file, ".", "BNA",
                H5T.IEEE_F32BE, m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create_by_name(m_v0_class_file, ".", "BSA",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create_by_name(m_v2_class_file, ".", "BSA",
                H5T.IEEE_F32BE, m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Acreate_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Acreate_by_nameTest2()
        {
            Assert.IsFalse(
                H5A.create(Utilities.InvalidId, "A",
                            H5T.IEEE_F32BE, m_space_null) >= 0);
            Assert.IsFalse(
                H5A.create(m_v0_test_file, "A",
                Utilities.InvalidId, m_space_null) >= 0);
            Assert.IsFalse(
                H5A.create(m_v2_test_file, "A",
                H5T.IEEE_F32BE, Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Adelete</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AdeleteTest1()
        {
            var att = H5A.create(m_v0_class_file, "DNA", H5T.IEEE_F32BE,
                m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "DNA", H5T.IEEE_F32BE,
               m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_class_file, "DSA", H5T.IEEE_F32BE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "DSA", H5T.IEEE_F32BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            Assert.IsTrue(H5A.delete(m_v0_class_file, "DNA") >= 0);
            Assert.IsTrue(H5A.delete(m_v0_class_file, "DSA") >= 0);
            Assert.IsTrue(H5A.delete(m_v2_class_file, "DNA") >= 0);
            Assert.IsTrue(H5A.delete(m_v2_class_file, "DSA") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Adelete</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AdeleteTest2()
        {
            Assert.IsFalse(
                H5A.delete(Utilities.InvalidId, "A") >= 0);
            Assert.IsFalse(H5A.delete(m_v0_test_file, ".") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Adelete_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Adelete_by_idxTest1()
        {
            // use test-local files, because we don't know what's out there
            // at the class level, create two attributes in each file

            var att = H5A.create(m_v0_test_file, "DNA", H5T.IEEE_F32BE,
                m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "DNA", H5T.IEEE_F32BE,
               m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "DSA", H5T.IEEE_F32BE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_test_file, "DSA", H5T.IEEE_F32BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            // we have two attributes, delete the one in first position twice
            Assert.IsTrue(H5A.delete_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0) >= 0);
            Assert.IsTrue(H5A.delete_by_idx(m_v0_test_file, ".",
                H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0) >= 0);

            // we have two attributes, first delete the one in second position
            // then the one in first position
            Assert.IsTrue(H5A.delete_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 1) >= 0);
            Assert.IsTrue(H5A.delete_by_idx(m_v2_test_file, ".",
                H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Adelete_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Adelete_by_idxTest2()
        {
            Assert.IsFalse(
                H5A.delete_by_idx(Utilities.InvalidId, ".",
                            H5.index_t.NAME, H5.iter_order_t.NATIVE, 10)
                                                                >= 0);
            Assert.IsFalse(
                H5A.delete_by_idx(m_v0_class_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE, 1024)
                >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Adelete_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Adelete_by_nameTest1()
        {
            var att = H5A.create(m_v0_class_file, "DNA", H5T.IEEE_F32BE,
                m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "DNA", H5T.IEEE_F32BE,
               m_space_null);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_class_file, "DSA", H5T.IEEE_F32BE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v2_class_file, "DSA", H5T.IEEE_F32BE,
               m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            Assert.IsTrue(H5A.delete_by_name(m_v0_class_file, ".", "DNA") >= 0);
            Assert.IsTrue(H5A.delete_by_name(m_v0_class_file, ".", "DSA") >= 0);
            Assert.IsTrue(H5A.delete_by_name(m_v2_class_file, ".", "DNA") >= 0);
            Assert.IsTrue(H5A.delete_by_name(m_v2_class_file, ".", "DSA") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Adelete_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Adelete_by_nameTest2()
        {
            Assert.IsFalse(
                H5A.delete_by_name(Utilities.InvalidId, "A", ".")
                                                                >= 0);
            Assert.IsFalse(H5A.delete_by_name(m_v0_test_file, ".", ".") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aexists</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AexistsTest1()
        {
            var check = H5A.exists(m_v0_class_file, ".");

            Assert.IsTrue(check >= 0);
            check = H5A.exists(m_v0_class_file, "NAC");

            Assert.IsTrue(check >= 0);
            check = H5A.exists(m_v2_class_file, "A");

            Assert.IsTrue(check >= 0);

            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            check = H5A.exists(m_v2_test_file, "A");

            Assert.IsTrue(check > 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aexists</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AexistsTest2()
        {
            Assert.IsFalse(
                H5A.exists(Utilities.InvalidId, ".") >= 0);
            Assert.IsFalse(
                H5A.exists(m_v2_class_file, "") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aexists_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aexists_by_nameTest1()
        {
            var check = H5A.exists_by_name(m_v0_class_file, ".", ".");

            Assert.AreEqual(0, check);
            check = H5A.exists_by_name(m_v0_class_file, ".", "NAC");

            Assert.IsTrue(check >= 0);
            check = H5A.exists_by_name(m_v2_class_file, ".", "A");

            Assert.IsTrue(check >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aexists_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aexists_by_nameTest2()
        {
            Assert.IsTrue(H5A.exists_by_name(Utilities.InvalidId, ".", "missing") < 0);
            Assert.IsFalse(
                H5A.exists_by_name(m_v2_class_file, ".", "") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_create_plist</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aget_create_plistTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            var acpl = H5A.get_create_plist(att);

            Assert.IsTrue(acpl >= 0);
            Assert.IsTrue(H5P.close(acpl) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            acpl = H5A.get_create_plist(att);

            Assert.IsTrue(acpl >= 0);
            Assert.IsTrue(H5P.close(acpl) >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aget_create_plist</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aget_create_plistTest2()
        {
            Assert.IsFalse(
                H5A.get_create_plist(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aopen</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5AopenTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open(m_v2_test_file, "A");

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open(m_v0_test_file, "A");

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aopen</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5AopenTest2()
        {
            Assert.IsFalse(
                H5A.open(Utilities.InvalidId, ".") >= 0);
            Assert.IsFalse(
                H5A.open(m_v2_class_file, "") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aopen_by_idx</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aopen_by_idxTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            att = H5A.create(m_v2_test_file, "AA", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open_by_idx(m_v2_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open_by_idx(m_v2_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 1);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open_by_idx(m_v0_test_file, ".", H5.index_t.NAME,
                H5.iter_order_t.NATIVE, 0);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aopen_by_idx</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aopen_by_idxTest2()
        {
            Assert.IsFalse(
                H5A.open_by_idx(Utilities.InvalidId, ".",
                            H5.index_t.NAME, H5.iter_order_t.NATIVE,
                            44) >= 0);
            Assert.IsFalse(
                H5A.open_by_idx(m_v2_class_file, ".",
                H5.index_t.NAME, H5.iter_order_t.NATIVE,
                hsize_t.MaxValue) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aopen_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Aopen_by_nameTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open_by_name(m_v2_test_file, ".", "A");

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);

            att = H5A.open_by_name(m_v0_test_file, ".", "A");

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Aopen_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Aopen_by_nameTest2()
        {
            Assert.IsFalse(
                H5A.open_by_name(Utilities.InvalidId, ".", "") >= 0);
            Assert.IsFalse(
                H5A.open_by_name(m_v2_class_file, ".", "") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Arename</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5ArenameTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            Assert.IsTrue(H5A.rename(m_v2_test_file, "A", "new A") >= 0);
            Assert.IsFalse(H5A.rename(m_v2_test_file, "A", "new A") >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            Assert.IsTrue(H5A.rename(m_v0_test_file, "A", "new A") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Arename</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5ArenameTest2()
        {
            Assert.IsFalse(
                H5A.rename(Utilities.InvalidId, "foo", "bar") >= 0);
            Assert.IsFalse(H5A.rename(m_v0_test_file, "foo", "bar") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Arename_by_name</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Arename_by_nameTest1()
        {
            var att = H5A.create(m_v2_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            Assert.IsTrue(H5A.rename_by_name(m_v2_test_file, ".", "A", "new A")
                >= 0);
            Assert.IsFalse(
                H5A.rename_by_name(m_v2_test_file, ".", "A", "new A") >= 0);

            att = H5A.create(m_v0_test_file, "A", H5T.IEEE_F64LE,
                m_space_scalar);

            Assert.IsTrue(att >= 0);
            Assert.IsTrue(H5A.close(att) >= 0);
            Assert.IsTrue(
                H5A.rename_by_name(m_v0_test_file, ".", "A", "new A") >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Arename_by_name</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Arename_by_nameTest2()
        {
            Assert.IsFalse(
                H5A.rename_by_name(
                            Utilities.InvalidId, ".", "foo", "bar") >= 0);
            Assert.IsFalse(
                H5A.rename_by_name(m_v0_test_file, ".", "foo", "bar") >= 0);
        }
    }
}
