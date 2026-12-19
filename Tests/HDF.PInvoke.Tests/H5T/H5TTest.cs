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
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using hid_t = System.Int64;
using hsize_t = System.UInt64;

namespace UnitTests
{
    /// <summary>Exercises the H5T API against the native library.</summary>
    [TestClass]
    [TestCategory("H5T")]
    public class H5TTest
    {
        /// <summary>
        /// Creates the native resources shared by this test fixture.
        /// </summary>
        [ClassInitialize]
        public static void ClassInit(TestContext _)
        {
            // Share one file per format across the fixture.
            m_v0_class_file = Utilities.CreateMemoryFile(out m_v0_class_file_name,
                H5F.libver_t.EARLIEST);

            Assert.IsTrue(m_v0_class_file >= 0);
            m_v2_class_file = Utilities.CreateMemoryFile(out m_v2_class_file_name);

            Assert.IsTrue(m_v2_class_file >= 0);
        }

        /// <summary>
        /// Creates fresh native resources for the current test.
        /// </summary>
        [TestInitialize]
        public void Init()
        {
            Utilities.DisableErrorPrinting();

            // Isolate changes made by each test.
            m_v0_test_file = Utilities.CreateMemoryFile(out m_v0_test_file_name,
                H5F.libver_t.EARLIEST);

            Assert.IsTrue(m_v0_test_file >= 0);

            m_v2_test_file = Utilities.CreateMemoryFile(out m_v2_test_file_name);

            Assert.IsTrue(m_v2_test_file >= 0);

            // Test a few datatype aliases
            Assert.IsTrue(H5T.INTEL_I8 > 0);
            Assert.IsTrue(H5T.INTEL_I8 == H5T.STD_I8LE);

            Assert.IsTrue(H5T.MIPS_B16 > 0);
            Assert.IsTrue(H5T.MIPS_B16 == H5T.STD_B16BE);

            Assert.IsTrue(H5T.ALPHA_F32 > 0);
            Assert.IsTrue(H5T.ALPHA_F32 == H5T.IEEE_F32LE);
        }

        /// <summary>
        /// Closes and removes the native resources created for the current test.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
            // close the test-local files
            Assert.IsTrue(H5F.close(m_v0_test_file) >= 0);
            Assert.IsTrue(H5F.close(m_v2_test_file) >= 0);
            File.Delete(m_v0_test_file_name);
            File.Delete(m_v2_test_file_name);
        }

        /// <summary>
        /// Closes and removes the native resources shared by this test fixture.
        /// </summary>
        [ClassCleanup]
        public static void ClassCleanup()
        {
            // close the global test files
            Assert.IsTrue(H5F.close(m_v0_class_file) >= 0);
            Assert.IsTrue(H5F.close(m_v2_class_file) >= 0);
            File.Delete(m_v0_class_file_name);
            File.Delete(m_v2_class_file_name);
        }

        /// <summary>
        /// Retains the fixture's v0 class file identifier.
        /// </summary>
        private static hid_t m_v0_class_file = -1;

        /// <summary>
        /// Retains the fixture's v0 class file name path.
        /// </summary>
        private static string m_v0_class_file_name;

        /// <summary>
        /// Retains the fixture's v2 class file identifier.
        /// </summary>
        private static hid_t m_v2_class_file = -1;

        /// <summary>
        /// Retains the fixture's v2 class file name path.
        /// </summary>
        private static string m_v2_class_file_name;

        /// <summary>
        /// Retains the fixture's v0 test file identifier.
        /// </summary>
        private hid_t m_v0_test_file = -1;

        /// <summary>
        /// Retains the fixture's v0 test file name path.
        /// </summary>
        private string m_v0_test_file_name;

        /// <summary>
        /// Retains the fixture's v2 test file identifier.
        /// </summary>
        private hid_t m_v2_test_file = -1;

        /// <summary>
        /// Retains the fixture's v2 test file name path.
        /// </summary>
        private string m_v2_test_file_name;

        /// <summary>
        /// Exercises the native <c>H5Tarray_create</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Tarray_createTest1()
        {
            var dims = new hsize_t[] { 3, 3 };
            var dtype = H5T.array_create(H5T.IEEE_F64LE, (uint)dims.Length,
                dims);

            Assert.IsTrue(dtype >= 0);
            Assert.IsTrue(H5T.close(dtype) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tarray_create</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Tarray_createTest2()
        {
            var dims = new hsize_t[] { 3, 3 };
            var dtype = H5T.array_create(H5T.IEEE_F64LE, 0, dims);

            Assert.IsFalse(dtype >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tarray_create</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Tarray_createTest3()
        {
            var dims = new hsize_t[] { 3, 3 };
            var dtype = H5T.array_create(Utilities.InvalidId,
                (uint)dims.Length, dims);

            Assert.IsFalse(dtype >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tclose</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5TcloseTest1()
        {
            var dtype = H5T.copy(H5T.IEEE_F64LE);

            Assert.IsTrue(dtype >= 0);
            Assert.IsTrue(H5T.close(dtype) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tclose</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5TcloseTest2()
        {
            Assert.IsFalse(H5T.close(H5T.IEEE_F64LE) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tclose</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5TcloseTest3()
        {
            Assert.IsFalse(H5T.close(Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcommit</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5TcommitTest1()
        {
            var dtype = H5T.copy(H5T.IEEE_F64LE);

            Assert.IsTrue(dtype >= 0);
            Assert.IsTrue(H5T.commit(m_v0_test_file, "foo", dtype) >= 0);

            // can't commit twice
            Assert.IsFalse(H5T.commit(m_v0_test_file, "bar", dtype) >= 0);

            // can't commit to different files
            Assert.IsFalse(H5T.commit(m_v2_test_file, "bar", dtype) >= 0);
            Assert.IsTrue(H5T.close(dtype) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcommit</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5TcommitTest2()
        {
            // can't commit pre-defined types
            Assert.IsFalse(
                H5T.commit(m_v0_test_file, "foo", H5T.IEEE_F64BE) >= 0);
            Assert.IsFalse(
                H5T.commit(m_v2_test_file, "bar", H5T.IEEE_F64BE) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcommit</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5TcommitTest3()
        {
            Assert.IsFalse(
                H5T.commit(m_v0_test_file, "foo",
                            Utilities.InvalidId) >= 0);
            Assert.IsFalse(
                H5T.commit(Utilities.InvalidId, "foo",
                Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcommit_anon</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Tcommit_anonTest1()
        {
            var dtype = H5T.copy(H5T.IEEE_F64LE);

            Assert.IsTrue(dtype >= 0);
            Assert.IsTrue(H5T.commit_anon(m_v0_test_file, dtype) >= 0);

            // can't commit twice
            Assert.IsFalse(H5T.commit_anon(m_v0_test_file, dtype) >= 0);

            // can't commit to different files
            Assert.IsFalse(H5T.commit_anon(m_v2_test_file, dtype) >= 0);
            Assert.IsTrue(H5T.close(dtype) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcommit_anon</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Tcommit_anonTest2()
        {
            // can't commit pre-defined types
            Assert.IsFalse(
                H5T.commit_anon(m_v0_test_file, H5T.IEEE_F64BE) >= 0);
            Assert.IsFalse(
                H5T.commit_anon(m_v2_test_file, H5T.IEEE_F64BE) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcommit_anon</c> operation in scenario 3.
        /// </summary>
        [TestMethod]
        public void H5Tcommit_anonTest3()
        {
            Assert.IsFalse(
                H5T.commit_anon(m_v0_test_file,
                            Utilities.InvalidId) >= 0);
            Assert.IsFalse(
                H5T.commit_anon(Utilities.InvalidId,
                Utilities.InvalidId) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tcreate</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5TcreateTest1()
        {
            var dtype = H5T.create(H5T.class_t.STRING, H5T.VARIABLE);

            Assert.IsTrue(dtype >= 0);
            Assert.IsTrue(H5T.is_variable_str(dtype) > 0);
            Assert.IsTrue(H5T.close(dtype) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tget_tag</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5Tget_tagTest1()
        {
            var dtype = H5T.create(H5T.class_t.OPAQUE, new IntPtr(1024));

            Assert.IsTrue(dtype >= 0);

            Assert.IsTrue(
                H5T.set_tag(dtype, "Mary had a little lamb...") >= 0);

            var tag = H5T.get_tag(dtype);

            Assert.IsTrue(tag != IntPtr.Zero);

            Assert.IsTrue(Marshal.PtrToStringAnsi(tag)
                == "Mary had a little lamb...");

            Assert.IsTrue(H5.free_memory(tag) >= 0);

            Assert.IsTrue(H5T.close(dtype) >= 0);
        }

        /// <summary>
        /// Exercises the native <c>H5Tget_tag</c> operation in scenario 2.
        /// </summary>
        [TestMethod]
        public void H5Tget_tagTest2()
        {
            var tag = H5T.get_tag(Utilities.InvalidId);

            Assert.IsTrue(tag == IntPtr.Zero);
        }

        /// <summary>
        /// Exercises the native <c>H5Tinsert</c> operation in scenario 1.
        /// </summary>
        [TestMethod]
        public void H5TinsertTest1()
        {
            // a fixed-length string type
            var fls = H5T.create(H5T.class_t.STRING, new IntPtr(16));

            Assert.IsTrue(fls >= 0);
            Assert.IsTrue(H5T.is_variable_str(fls) == 0);

            // a variable-length string type
            var vls = H5T.create(H5T.class_t.STRING, H5T.VARIABLE);

            Assert.IsTrue(vls >= 0);
            Assert.IsTrue(H5T.is_variable_str(vls) > 0);

            // a key-value compound
            var size = new IntPtr(16 + IntPtr.Size);
            var kvt = H5T.create(H5T.class_t.COMPOUND, size);

            Assert.IsTrue(H5T.insert(kvt, "key", IntPtr.Zero, fls) >= 0);
            Assert.IsTrue(H5T.insert(kvt, "value", new IntPtr(16), vls) >= 0);
            Assert.IsTrue(H5T.close(vls) >= 0);
            Assert.IsTrue(H5T.close(fls) >= 0);

            // create a key-value dataset (3 elements)

            var fsp = H5S.create_simple(1, new hsize_t[] { 3 }, null);

            Assert.IsTrue(fsp >= 0);

            var dset = H5D.create(m_v2_class_file, "KeyVal", kvt, fsp);

            Assert.IsTrue(dset >= 0);
            Assert.IsTrue(H5S.close(fsp) >= 0);

            // write a 3 elements

            var keys = new string[] {
                "Key0123456789ABC", "Key0123456789DEF", "Key0123456789GHI"};

            var values = new IntPtr[3];
            values[0] = Marshal.StringToHGlobalAnsi("I am a managed String!");
            values[1] = Marshal.StringToHGlobalAnsi("I am also a managed String!");
            values[2] = Marshal.StringToHGlobalAnsi("I am another managed String!");

            var ms = new MemoryStream();
            var writer = new BinaryWriter(ms);

            for (var i = 0; i < 3; ++i)
            {
                writer.Write(Encoding.ASCII.GetBytes(keys[i]));

                if (IntPtr.Size == 8)
                {
                    writer.Write(values[i].ToInt64());
                }
                else
                {
                    writer.Write(values[i].ToInt32());
                }
            }

            var wdata = ms.ToArray();
            var hnd = GCHandle.Alloc(wdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.write(dset, kvt, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                hnd.AddrOfPinnedObject()) >= 0);

            hnd.Free();

            // now read it back

            var rdata = new byte[3 * size.ToInt32()];
            hnd = GCHandle.Alloc(rdata, GCHandleType.Pinned);

            Assert.IsTrue(H5D.read(dset, kvt, H5S.ALL, H5S.ALL, H5P.DEFAULT,
                 hnd.AddrOfPinnedObject()) >= 0);

            hnd.Free();

            // check it out

            var ms1 = new MemoryStream(rdata);
            var reader = new BinaryReader(ms1);

            for (var i = 0; i < 3; ++i)
            {
                var k = Encoding.ASCII.GetString(reader.ReadBytes(16));

                Assert.IsTrue(k == keys[i]);
                var ptr = IntPtr.Zero;

                if (IntPtr.Size == 8)
                {
                    ptr = new IntPtr(reader.ReadInt64());
                }
                else
                {
                    ptr = new IntPtr(reader.ReadInt32());
                }

                var v = Marshal.PtrToStringAnsi(ptr);

                Assert.IsTrue(v == Marshal.PtrToStringAnsi(values[i]));
                Assert.IsTrue(H5.free_memory(ptr) >= 0);
                Marshal.FreeHGlobal(values[i]);
            }

            Assert.IsTrue(H5D.close(dset) >= 0);
            Assert.IsTrue(H5T.close(kvt) >= 0);
        }
    }
}
