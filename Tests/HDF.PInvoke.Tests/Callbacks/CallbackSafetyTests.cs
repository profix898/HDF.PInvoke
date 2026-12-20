using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>Checks callback lifetimes, callback exception handling and argument validation at the native boundary.</summary>
    [TestClass]
    [TestCategory("Callbacks")]
    public unsafe class CallbackSafetyTests
    {
        /// <summary>Counts automatic error-handler invocations.</summary>
        private static int handled;

        /// <summary>Installs a handler whose only strong owner after return is the wrapper.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference InstallHandler()
        {
            // Capturing a local prevents the compiler from caching the delegate in a static field.
            var owner = new object();
            H5E.auto_t handler = (stack, data) =>
            {
                GC.KeepAlive(owner);
                handled++;

                return 0;
            };

            Assert.IsTrue(H5E.set_auto(H5E.DEFAULT, handler, IntPtr.Zero) >= 0);

            return new WeakReference(handler);
        }

        /// <summary>Installs a property callback without keeping an application-owned reference.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference InstallPropertyHandler(long access)
        {
            var owner = new object();
            H5L.elink_traverse_t handler = (a, b, c, d, flags, list, state) =>
            {
                GC.KeepAlive(owner);

                return 0;
            };
            Assert.IsTrue(H5P.set_elink_cb(access, handler, IntPtr.Zero) >= 0);

            return new WeakReference(handler);
        }

        /// <summary>A rejected update cannot invalidate the previous callback or callbacks on independent copies.</summary>
        [TestMethod]
        public void PropertyCallbackReplacementIsIsolated()
        {
            using var f = new TestFile();
            long list = f.List(H5P.LINK_ACCESS);
            var original = InstallPropertyHandler(list);
            long copy = f.Own(H5P.copy(list), H5P.close);
            Assert.IsTrue(H5P.set_elink_cb(list, null, (IntPtr)1) < 0);
            Verify(list, original);
            var replacement = InstallPropertyHandler(list);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            static void Verify(long target, WeakReference expected)
            {
                H5L.elink_traverse_t callback = null;
                var state = (IntPtr)1;
                TestFile.Check(H5P.get_elink_cb(target, ref callback, ref state));
                Assert.AreEqual(IntPtr.Zero, state);
                Assert.IsTrue(expected.IsAlive);
                Assert.AreEqual(Marshal.GetFunctionPointerForDelegate((H5L.elink_traverse_t)expected.Target),
                    Marshal.GetFunctionPointerForDelegate(callback));
            }

            Verify(list, replacement);
            Verify(copy, original);
        }

        /// <summary>Checks that a copy retains access to its callback after the original list closes.</summary>
        [TestMethod]
        public void CopiedPropertyListKeepsRegisteredCallbackAlive()
        {
            var access = H5P.create(H5P.LINK_ACCESS);
            long copy;
            WeakReference weak;

            try
            {
                weak = InstallPropertyHandler(access);
                copy = H5P.copy(access);
            }
            finally
            {
                H5P.close(access);
            }

            Assert.IsTrue(copy >= 0);

            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Assert.IsTrue(weak.IsAlive);
                H5L.elink_traverse_t callback = null;
                var state = IntPtr.Zero;
                Assert.IsTrue(H5P.get_elink_cb(copy, ref callback, ref state) >= 0);
                Assert.IsNotNull(callback);
            }
            finally
            {
                H5P.close(copy);
            }
        }

        /// <summary>Registers an image allocator while the synchronous data-copy callback clears the caller-owned table.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference RegisterMutableImageTable(long access)
        {
            var owner = new object();
            var table = new H5FD.file_image_callbacks_t();
            table.image_malloc = (size, operation, data) =>
            {
                GC.KeepAlive(owner);

                return H5.allocate_memory(size, 0);
            };
            var allocator = new WeakReference(table.image_malloc);
            table.udata = new IntPtr(1);
            table.udata_free = static data => 0;
            table.udata_copy = data =>
            {
                table = default;

                return data;
            };
            Assert.IsTrue(H5P.set_file_image_callbacks(access, ref table) >= 0);
            Assert.IsNull(table.image_malloc);

            return allocator;
        }

        /// <summary>Checks that native HDF5 retains the delegates from the original registration snapshot.</summary>
        [TestMethod]
        public void ReentrantImageCallbackRetainsOriginalAllocator()
        {
            var access = H5P.create(H5P.FILE_ACCESS);

            try
            {
                var allocator = RegisterMutableImageTable(access);
                Collect();
                Assert.IsTrue(allocator.IsAlive);
            }
            finally
            {
                H5P.close(access);
            }
        }

        /// <summary>Registers an identifier type whose release callback is owned only by the wrapper.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference RegisterType(out H5I.type_t type)
        {
            var owner = new object();
            H5I.free_t release = (obj, request) =>
            {
                GC.KeepAlive(owner);

                return 0;
            };
            type = H5I.register_type2(0, release);

            Assert.IsTrue(type >= 0);

            return new WeakReference(release);
        }

        /// <summary>Forces a full collection so only rooted delegates survive.</summary>
        private static void Collect()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        /// <summary>Checks an installed error handler survives a default-stack close and remains usable through a copied stack.</summary>
        [TestMethod]
        public void ErrorHandlerSurvivesDefaultCloseAndStackCopy()
        {
            H5E.auto_t previous = null;
            var previousData = IntPtr.Zero;

            Assert.IsTrue(H5E.get_auto(H5E.DEFAULT, ref previous, ref previousData) >= 0);

            try
            {
                handled = 0;
                var handler = InstallHandler();

                Assert.IsTrue(H5E.close_stack(H5E.DEFAULT) >= 0);
                Collect();

                Assert.IsTrue(handler.IsAlive);
                Assert.IsTrue(H5G.open(-1, "missing") < 0);
                Assert.AreEqual(1, handled);
                var copy = H5E.get_current_stack();

                Assert.IsTrue(copy >= 0);

                try
                {
                    Assert.IsTrue(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero) >= 0);
                    Collect();

                    Assert.IsTrue(handler.IsAlive);
                    H5E.auto_t copied = null;
                    var data = IntPtr.Zero;

                    Assert.IsTrue(H5E.get_auto(copy, ref copied, ref data) >= 0);
                    Assert.AreEqual(0, copied(copy, data));
                }
                finally
                {
                    H5E.close_stack(copy);
                }
            }
            finally
            {
                H5E.set_auto(H5E.DEFAULT, previous, previousData);
            }
        }

        /// <summary>Provides an instance method for testing equal delegates with distinct identities.</summary>
        private int OnInsert(IntPtr info, IntPtr state) => 0;

        /// <summary>Registers equal callbacks on separate event sets.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private WeakReference[] RegisterEventHandlers(long first, long second)
        {
            var a = new H5ES.event_insert_t(OnInsert);
            var b = new H5ES.event_insert_t(OnInsert);

            Assert.AreEqual(a, b);
            Assert.AreNotSame(a, b);
            Assert.IsTrue(H5ES.register_insert_func(first, a, IntPtr.Zero) >= 0);
            Assert.IsTrue(H5ES.register_insert_func(second, b, IntPtr.Zero) >= 0);

            return new[] { new WeakReference(a), new WeakReference(b) };
        }

        /// <summary>A retained event-set identifier keeps its distinct native callback target alive.</summary>
        [TestMethod]
        public void RetainedEventSetsKeepDistinctCallbackInstances()
        {
            var first = H5ES.create();
            var second = H5ES.create();

            try
            {
                var handlers = RegisterEventHandlers(first, second);

                Assert.IsTrue(H5I.inc_ref(second) > 1);
                Assert.IsTrue(H5ES.close(second) >= 0);
                Collect();

                Assert.IsTrue(handlers[0].IsAlive);
                Assert.IsTrue(handlers[1].IsAlive);
            }
            finally
            {
                H5ES.close(first);
                H5ES.close(second);
            }
        }

        /// <summary>Attempts to install a conversion for invalid datatype identifiers.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference RegisterInvalidConversion()
        {
            var owner = new object();
            H5T.conv_t callback = (src, dst, data, count, stride, backgroundStride, buffer, background, properties) =>
            {
                GC.KeepAlive(owner);

                return 0;
            };

            Assert.IsTrue(H5T.register(H5T.pers_t.HARD, "invalid", -1, -1, callback) < 0);

            return new WeakReference(callback);
        }

        /// <summary>A rejected conversion registration leaves no permanent managed root.</summary>
        [TestMethod]
        public void FailedConversionRegistrationReleasesDelegate()
        {
            var callback = RegisterInvalidConversion();
            Collect();

            Assert.IsFalse(callback.IsAlive);
        }

        /// <summary>Checks an identifier-type release callback is rooted until its type is destroyed.</summary>
        [TestMethod]
        public void IdentifierTypeCallbackRemainsRootedUntilDestroyed()
        {
            WeakReference released = null;
            Exception failure = null;
            // Mono scans stacks conservatively. Retire the native callback thread before testing collection.
            var worker = new System.Threading.Thread(() =>
            {
                try
                {
                    released = RegisterType(out var type);

                    try
                    {
                        Collect();
                        Assert.IsTrue(released.IsAlive);
                        Assert.IsTrue(H5I.register(type, new IntPtr(1234)) >= 0);
                    }
                    finally
                    {
                        Assert.IsTrue(H5I.destroy_type(type) >= 0);
                    }
                }
                catch (Exception error)
                {
                    failure = error;
                }
            });
            worker.Start();
            worker.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();

            Collect();
            Assert.IsNotNull(released);
            Assert.IsFalse(released.IsAlive);
        }

        /// <summary>Checks exceptions from synchronous callbacks surface after native frames have unwound.</summary>
        [TestMethod]
        public void SynchronousCallbackExceptionsAreRethrown()
        {
            var path = Path.Combine(Path.GetTempPath(), "callback-safety-" + Guid.NewGuid() + ".h5");
            var file = H5F.create(path, H5F.ACC_TRUNC);
            var space = H5S.create_simple(1, new ulong[] { 4 }, null);
            var creation = H5P.create(H5P.DATASET_CREATE);
            long dataset = -1;
            var type = H5I.register_type2(0, null);

            try
            {
                Assert.IsTrue(H5P.set_chunk(creation, 1, new ulong[] { 4 }) >= 0);
                dataset = H5D.create(file, "data", H5T.NATIVE_INT, space, H5P.DEFAULT, creation);

                Assert.IsTrue(dataset >= 0);
                var values = new[] { 1, 2, 3, 4 };
                var target = new int[2];

                fixed (int* source = values, destination = target)
                {
                    var sourcePointer = (IntPtr)source;
                    var destinationPointer = (IntPtr)destination;

                    Assert.IsTrue(H5D.write(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, sourcePointer) >= 0);
                    Assert.ThrowsExactly<InvalidOperationException>(() => H5D.chunk_iter(dataset, H5P.DEFAULT,
                        (offset, filters, address, size, state) => throw new InvalidOperationException("chunk"), IntPtr.Zero));
                    Assert.ThrowsExactly<InvalidOperationException>(() => H5D.gather(space, sourcePointer, H5T.NATIVE_INT,
                        new IntPtr(2 * sizeof(int)), destinationPointer,
                        (buffer, used, state) => throw new InvalidOperationException("gather"), IntPtr.Zero));
                }

                Assert.IsTrue(type >= 0 && H5I.register(type, new IntPtr(1234)) >= 0);
                Assert.ThrowsExactly<InvalidOperationException>(() => H5I.iterate(type,
                    (identifier, state) => throw new InvalidOperationException("iterate"), IntPtr.Zero));
                Assert.ThrowsExactly<InvalidOperationException>(() => H5I.search(type,
                    (obj, identifier, key) => throw new InvalidOperationException("search"), IntPtr.Zero));

                // The library remains usable after a callback failure.
                Assert.IsTrue(H5D.chunk_iter(dataset, H5P.DEFAULT, (offset, filters, address, size, state) => 0, IntPtr.Zero) >= 0);
            }
            finally
            {
                H5I.destroy_type(type);

                if (dataset >= 0)
                {
                    H5D.close(dataset);
                }

                H5P.close(creation);
                H5S.close(space);
                H5F.close(file);
                File.Delete(path);
            }
        }

        /// <summary>Checks null strings do not reach the native string copies in H5Epush2.</summary>
        [TestMethod]
        public void PushAcceptsNullStrings()
        {
            var stack = H5E.create_stack();

            Assert.IsTrue(stack >= 0);

            try
            {
                Assert.IsTrue(H5E.push(stack, null, null, 1, H5E.ERR_CLS, H5E.ARGS, H5E.BADVALUE, null) >= 0);
                Assert.AreEqual(1L, H5E.get_num(stack).ToInt64());
            }
            finally
            {
                H5E.close_stack(stack);
            }
        }

        /// <summary>Checks array overloads reject counts larger than the supplied arrays.</summary>
        [TestMethod]
        public void ArrayCountsAreValidated()
        {
            var creation = H5P.create(H5P.DATASET_CREATE);

            try
            {
                Assert.IsTrue(H5P.set_chunk(creation, 2, new ulong[] { 2, 3 }) >= 0);
                Assert.ThrowsExactly<ArgumentException>(() => H5P.get_chunk(creation, 2, new ulong[1]));
                uint flags = 0, config = 0;
                ulong count = 0;
                var capacity = new IntPtr(2);

                Assert.ThrowsExactly<ArgumentException>(() => H5P.get_filter2(creation, 0, ref flags, ref count, null, capacity, new byte[1], ref config));
                Assert.ThrowsExactly<ArgumentException>(() => H5P.get_filter(creation, 0, ref flags, ref capacity, new uint[1], IntPtr.Zero, null, ref config));
                Assert.ThrowsExactly<ArgumentException>(() => H5P.get_filter_by_id(creation, H5Z.filter_t.DEFLATE, ref flags, ref capacity, null, capacity, new byte[1], ref config));
                var dims = new ulong[2];

                Assert.AreEqual(2, H5P.get_chunk(creation, 2, dims));
                CollectionAssert.AreEqual(new ulong[] { 2, 3 }, dims);
                Assert.ThrowsExactly<ArgumentException>(() => H5P.set_filter(creation, H5Z.filter_t.DEFLATE, 0, new IntPtr(2), new uint[1]));
                Assert.IsTrue(H5P.set_filter(creation, H5Z.filter_t.DEFLATE, 0, new IntPtr(1), new uint[] { 6 }) >= 0);
                Assert.ThrowsExactly<ArgumentException>(() => H5P.modify_filter(creation, H5Z.filter_t.DEFLATE, 0, new IntPtr(2), new uint[1]));
            }
            finally
            {
                H5P.close(creation);
            }
        }

        /// <summary>Checks chunk coordinate arrays are matched against the dataset rank.</summary>
        [TestMethod]
        public void ChunkOffsetsMatchDatasetRank()
        {
            var path = Path.Combine(Path.GetTempPath(), "chunk-offset-" + Guid.NewGuid() + ".h5");
            var file = H5F.create(path, H5F.ACC_TRUNC);
            var space = H5S.create_simple(2, new ulong[] { 2, 2 }, null);
            var creation = H5P.create(H5P.DATASET_CREATE);
            long dataset = -1;

            try
            {
                Assert.IsTrue(H5P.set_chunk(creation, 2, new ulong[] { 2, 2 }) >= 0);
                dataset = H5D.create(file, "data", H5T.NATIVE_INT, space, H5P.DEFAULT, creation);

                Assert.IsTrue(dataset >= 0);
                var values = new[] { 1, 2, 3, 4 };
                var output = new int[4];

                fixed (int* source = values, destination = output)
                {
                    var sourcePointer = (IntPtr)source;
                    var destinationPointer = (IntPtr)destination;
                    uint mask = 0;

                    Assert.IsTrue(H5D.read_chunk(-1, H5P.DEFAULT, Array.Empty<ulong>(), ref mask, destinationPointer) < 0);
                    Assert.ThrowsExactly<ArgumentException>(() => H5D.write_chunk(dataset, H5P.DEFAULT, 0, new ulong[1], new IntPtr(16), sourcePointer));
                    Assert.ThrowsExactly<ArgumentNullException>(() => H5D.read_chunk(dataset, H5P.DEFAULT, (ulong[])null, ref mask, destinationPointer));
                    Assert.IsTrue(H5D.write_chunk(dataset, H5P.DEFAULT, 0, new ulong[] { 0, 0 }, new IntPtr(16), sourcePointer) >= 0);
                    Assert.IsTrue(H5D.read_chunk(dataset, H5P.DEFAULT, new ulong[] { 0, 0 }, ref mask, destinationPointer) >= 0);
                }

                CollectionAssert.AreEqual(values, output);
            }
            finally
            {
                if (dataset >= 0)
                {
                    H5D.close(dataset);
                }

                H5P.close(creation);
                H5S.close(space);
                H5F.close(file);
                File.Delete(path);
            }
        }
    }
}
