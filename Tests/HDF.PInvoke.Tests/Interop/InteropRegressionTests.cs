using System;
using System.IO;
using System.Runtime.InteropServices;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>
    /// Groups regression checks for Interop Regression.
    /// </summary>
    [TestClass]
    [TestCategory("Interop")]
    public unsafe class InteropRegressionTests
    {
        /// <summary>
        /// Verifies chunk Count Failure Remains Negative.
        /// </summary>
        [TestMethod]
        public void ChunkCountFailureRemainsNegative()
        {
            ulong chunks = 0;

            Assert.IsTrue(H5D.get_num_chunks(-1, H5S.ALL, ref chunks) < 0);
        }

        /// <summary>
        /// Verifies error Detection Setting Round Trips.
        /// </summary>
        [TestMethod]
        public void ErrorDetectionSettingRoundTrips()
        {
            var properties = H5P.create(H5P.DATASET_XFER);

            Assert.IsTrue(properties >= 0);

            try
            {
                Assert.AreEqual(H5Z.EDC_t.ENABLE, H5P.get_edc_check(properties));
                Assert.IsTrue(H5P.set_edc_check(properties, H5Z.EDC_t.DISABLE) >= 0);
                Assert.AreEqual(H5Z.EDC_t.DISABLE, H5P.get_edc_check(properties));
            }
            finally
            {
                H5P.close(properties);
            }
        }

        /// <summary>
        /// Verifies identifier Type Reference Count Round Trips.
        /// </summary>
        [TestMethod]
        public void IdentifierTypeReferenceCountRoundTrips()
        {
            var type = H5I.register_type((IntPtr)64, 0, null);

            Assert.IsTrue((int)type >= 0);

            try
            {
                Assert.AreEqual(1, H5I.H5Iget_type_ref(type));
                Assert.AreEqual(2, H5I.inc_type_ref(type));
                Assert.AreEqual(2, H5I.H5Iget_type_ref(type));
                Assert.AreEqual(2, H5I.get_type_ref(type));
            }
            finally
            {
                H5I.destroy_type(type);
            }
        }

        /// <summary>
        /// Reads the cached converter state through its native-owned pointer.
        /// </summary>
        [TestMethod]
        public unsafe void ConversionDataIsReturnedAsNativeOwnedPointer()
        {
            // Conversion paths are cached. Establish their state independently of earlier tests.
            double buffer = 0;
            *(int*)&buffer = 17;
            Assert.IsTrue(H5T.convert(H5T.NATIVE_INT, H5T.NATIVE_DOUBLE, (IntPtr)1, (IntPtr)(&buffer), IntPtr.Zero) >= 0);
            Assert.AreEqual(17d, buffer);

            var converter = H5T.find(H5T.NATIVE_INT, H5T.NATIVE_DOUBLE, out var pointer);

            Assert.IsNotNull(converter);
            Assert.AreNotEqual(IntPtr.Zero, pointer);
            var data = Marshal.PtrToStructure<H5T.cdata_t>(pointer);

            Assert.AreEqual(H5T.cmd_t.CONV, data.command);
            Assert.AreEqual(H5T.bkg_t.NO, data.need_bkg);

            GC.KeepAlive(converter);
        }

        /// <summary>
        /// Verifies page Buffer Counters Fill Both Elements And Reject Short Arrays.
        /// </summary>
        [TestMethod]
        public void PageBufferCountersFillBothElementsAndRejectShortArrays()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".h5");
            long creation = H5P.create(H5P.FILE_CREATE), access = H5P.create(H5P.FILE_ACCESS), file = -1;

            try
            {
                Assert.IsTrue(H5P.set_file_space_strategy(creation, H5F.fspace_strategy_t.PAGE, 0, 1) >= 0);
                Assert.IsTrue(H5P.set_page_buffer_size(access, (IntPtr)16384, 0, 0) >= 0);
                file = H5F.create(path, H5F.ACC_TRUNC, creation, access);

                Assert.IsTrue(file >= 0);
                var counts = new uint[5][];

                for (var i = 0; i < counts.Length; i++)
                {
                    counts[i] = new[] { uint.MaxValue, uint.MaxValue };
                }

                Assert.IsTrue(H5F.get_page_buffering_stats(file, counts[0], counts[1], counts[2], counts[3], counts[4]) >= 0);

                foreach (var pair in counts)
                {
                    Assert.AreNotEqual(uint.MaxValue, pair[0]);
                    Assert.AreNotEqual(uint.MaxValue, pair[1]);
                }

                Assert.IsTrue(H5F.reset_page_buffering_stats(file) >= 0);
                Assert.IsTrue(H5F.get_page_buffering_stats(file, counts[0], counts[1], counts[2], counts[3], counts[4]) >= 0);

                foreach (var pair in counts)
                {
                    foreach (var count in pair)
                    {
                        Assert.AreEqual(0u, count);
                    }
                }

                for (var i = 0; i < counts.Length; i++)
                {
                    var saved = counts[i];
                    counts[i] = new uint[1];

                    Assert.ThrowsExactly<ArgumentException>(() => H5F.get_page_buffering_stats(file, counts[0], counts[1], counts[2], counts[3], counts[4]));
                    counts[i] = null;

                    Assert.ThrowsExactly<ArgumentNullException>(() => H5F.get_page_buffering_stats(file, counts[0], counts[1], counts[2], counts[3], counts[4]));
                    counts[i] = saved;
                }
            }
            finally
            {
                if (file >= 0)
                {
                    H5F.close(file);
                }

                H5P.close(access);
                H5P.close(creation);
                File.Delete(path);
            }
        }

        /// <summary>
        /// Verifies append Callback Reads All Dimensions.
        /// </summary>
        [TestMethod]
        public void AppendCallbackReadsAllDimensions()
        {
            var observed = new ulong[2];
            H5D.append_cb_t callback = (id, dimensions, state) =>
            {
                observed[0] = ((ulong*)dimensions)[0];
                observed[1] = ((ulong*)dimensions)[1];

                return 0;
            };
            var dimensions = stackalloc ulong[] { 4, 7 };

            // Call the unmanaged thunk, so the test exercises reverse P/Invoke marshalling.
            var invoke = (delegate* unmanaged[Cdecl]<long, ulong*, IntPtr, int>)Marshal.GetFunctionPointerForDelegate(callback);

            Assert.AreEqual(0, invoke(0, dimensions, IntPtr.Zero));
            CollectionAssert.AreEqual(new ulong[] { 4, 7 }, observed);

            GC.KeepAlive(callback);
        }

        /// <summary>
        /// Verifies filter Callback Reads All Client Data.
        /// </summary>
        [TestMethod]
        public void FilterCallbackReadsAllClientData()
        {
            var observed = new uint[3];
            H5Z.func_t callback = (uint flags, IntPtr count, IntPtr values, IntPtr bytes, IntPtr capacity, IntPtr buffer) =>
            {
                for (var i = 0; i < (int)count; i++)
                {
                    observed[i] = ((uint*)values)[i];
                }

                return bytes;
            };
            var values = stackalloc uint[] { 10, 20, 30 };
            var invoke = (delegate* unmanaged[Cdecl]<uint, IntPtr, uint*, IntPtr, IntPtr*, IntPtr*, IntPtr>)Marshal.GetFunctionPointerForDelegate(callback);
            IntPtr capacity = (IntPtr)4, buffer = IntPtr.Zero;

            Assert.AreEqual((IntPtr)4, invoke(0, (IntPtr)3, values, (IntPtr)4, &capacity, &buffer));
            CollectionAssert.AreEqual(new uint[] { 10, 20, 30 }, observed);

            GC.KeepAlive(callback);
        }

        /// <summary>
        /// Verifies external Link Callback Receives Borrowed Utf8 Pointers And Flags Pointer.
        /// </summary>
        [TestMethod]
        public void ExternalLinkCallbackDecodesCompleteUtf8Names()
        {
            IntPtr[] observed = null;
            H5L.elink_traverse_t callback = (IntPtr parent, IntPtr group, IntPtr child, IntPtr name, IntPtr flagsPtr, long properties, IntPtr state) =>
            {
                observed = new[] { parent, group, child, name };
                *(uint*)flagsPtr = 23;

                return 0;
            };
            var utf8 = System.Text.Encoding.UTF8.GetBytes("/grüppe/数据\0");
            var text = Marshal.AllocCoTaskMem(utf8.Length);
            Marshal.Copy(utf8, 0, text, utf8.Length);

            try
            {
                var invoke = (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr, IntPtr, uint*, long, IntPtr, int>)Marshal.GetFunctionPointerForDelegate(callback);
                uint flags = 0;

                Assert.AreEqual(0, invoke(text, text, text, text, &flags, 0, IntPtr.Zero));
                CollectionAssert.AreEqual(new[] { text, text, text, text }, observed);
                Assert.AreEqual(23u, flags);
            }
            finally
            {
                Marshal.FreeCoTaskMem(text);

                GC.KeepAlive(callback);
            }
        }

        /// <summary>
        /// Verifies free Callback Has Void Return And Preserves Arguments.
        /// </summary>
        [TestMethod]
        public void FreeCallbackHasVoidReturnAndPreservesArguments()
        {
            IntPtr observedMemory = IntPtr.Zero, observedContext = IntPtr.Zero;
            H5MM.free_t callback = (memory, context) =>
            {
                observedMemory = memory;
                observedContext = context;
            };
            var invoke = (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void>)Marshal.GetFunctionPointerForDelegate(callback);
            invoke((IntPtr)123, (IntPtr)456);

            Assert.AreEqual(typeof(void), typeof(H5MM.free_t).GetMethod("Invoke").ReturnType);
            Assert.AreEqual((IntPtr)123, observedMemory);
            Assert.AreEqual((IntPtr)456, observedContext);

            GC.KeepAlive(callback);
        }
    }
}
