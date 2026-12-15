using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DoNotParallelize]

namespace UnitTests
{
    /// <summary>
    /// Checks shared ABI contracts, managed bounds validation and callback lifetimes.
    /// </summary>
    [TestClass]
    public class LegacyRegressionTests
    {
        /// <summary>Rejects unsafe native counts before a managed buffer can be passed to HDF5.</summary>
        [TestMethod]
        public void ManagedArrayBoundsAreCheckedBeforeDispatch()
        {
            Assert.ThrowsExactly<ArgumentException>(() => H5S.create_simple(3, new ulong[2], null));
            Assert.ThrowsExactly<ArgumentException>(() => H5S.set_extent_simple(-1, 3, new ulong[3], new ulong[2]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.get_chunk(-1, -1, new ulong[1]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5A.get_name(-1, (IntPtr)8, new byte[1]));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.set_chunk(-1, 2, new ulong[1]));
        }

        /// <summary>Binds the exact array signature even when C# would prefer a span overload.</summary>
        internal static T ArrayMethod<T>(Type owner, string name) where T : Delegate
        {
            var parameters = typeof(T).GetMethod("Invoke").GetParameters().Select(p => p.ParameterType).ToArray();
            return (T)owner.GetMethod(name, parameters).CreateDelegate(typeof(T));
        }

        /// <summary>Exercises the array signatures explicitly even when span overloads have higher priority.</summary>
        [TestMethod]
        public void RankedArrayBuffersAreCheckedBeforeDispatch()
        {
            var dims = new ulong[] { 3, 5 };
            var space = H5S.create_simple(2, dims, null);
            var type = H5T.array_create(H5T.NATIVE_INT, 2, dims);
            try
            {
                Assert.IsTrue(space >= 0 && type >= 0);
                var shortBuffer = new ulong[1];
                var coordinates = new ulong[2];
                var bounds = ArrayMethod<Func<long, ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_select_bounds));
                var extent = ArrayMethod<Func<long, ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.get_simple_extent_dims));
                var arrayShape = ArrayMethod<Func<long, ulong[], int>>(typeof(H5T), nameof(H5T.get_array_dims));
                var points = ArrayMethod<Func<long, ulong, ulong, ulong[], int>>(typeof(H5S), nameof(H5S.get_select_elem_pointlist));
                var blocks = ArrayMethod<Func<long, ulong, ulong, ulong[], int>>(typeof(H5S), nameof(H5S.get_select_hyper_blocklist));
                var select = ArrayMethod<Func<long, H5S.seloper_t, IntPtr, ulong[], int>>(typeof(H5S), nameof(H5S.select_elements));
                var slab = ArrayMethod<Func<long, H5S.seloper_t, ulong[], ulong[], ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.select_hyperslab));
                var regular = ArrayMethod<Func<long, ulong[], ulong[], ulong[], ulong[], int>>(typeof(H5S), nameof(H5S.H5Sget_regular_hyperslab));
                var offset = ArrayMethod<Func<long, long[], int>>(typeof(H5S), nameof(H5S.offset_simple));

                Assert.ThrowsExactly<ArgumentException>(() => bounds(space, coordinates, shortBuffer));
                Assert.ThrowsExactly<ArgumentException>(() => extent(space, shortBuffer, null));
                Assert.ThrowsExactly<ArgumentException>(() => arrayShape(type, shortBuffer));
                Assert.ThrowsExactly<ArgumentException>(() => H5T.array_create(H5T.NATIVE_INT, 2, shortBuffer));
                Assert.ThrowsExactly<ArgumentException>(() => points(space, 0, 2, coordinates));
                Assert.ThrowsExactly<ArgumentException>(() => blocks(space, 0, 1, coordinates));
                Assert.ThrowsExactly<OverflowException>(() => blocks(space, 0, ulong.MaxValue, coordinates));
                Assert.ThrowsExactly<ArgumentException>(() => select(space, H5S.seloper_t.SET, (IntPtr)1, Array.Empty<ulong>()));
                Assert.ThrowsExactly<ArgumentException>(() => slab(space, H5S.seloper_t.SET, coordinates, shortBuffer, dims, null));
                Assert.ThrowsExactly<ArgumentException>(() => regular(space, null, null, shortBuffer, null));
                Assert.ThrowsExactly<ArgumentException>(() => offset(space, new long[1]));

                Assert.AreEqual(2, extent(space, null, coordinates));
                CollectionAssert.AreEqual(dims, coordinates);
                Assert.AreEqual(2, arrayShape(type, coordinates));
                CollectionAssert.AreEqual(dims, coordinates);
                Assert.IsTrue(slab(space, H5S.seloper_t.SET, new ulong[2], null, dims, null) >= 0);
                Assert.IsTrue(bounds(space, new ulong[2], coordinates) >= 0);
                CollectionAssert.AreEqual(new ulong[] { 2, 4 }, coordinates);
            }
            finally
            {
                if (type >= 0) H5T.close(type);
                if (space >= 0) H5S.close(space);
            }
        }

        /// <summary>Empty event sets produce deterministic outputs on both binding targets.</summary>
        [TestMethod]
        public void EmptyEventSetClearsOutputs()
        {
            UIntPtr remaining = (UIntPtr)99;
            byte failed = 7;
            Assert.AreEqual(0, H5ES.wait(H5ES.NONE, 0, out remaining, out failed));
            Assert.AreEqual(UIntPtr.Zero, remaining);
            Assert.AreEqual((byte)0, failed);
        }

        /// <summary>
        /// Checks the selected binding implementation, import count and requested host runtime.
        /// </summary>
        [TestMethod]
        public void BindingBackendMatchesTheSelectedTarget()
        {
            var assembly = typeof(H5).Assembly;
            var framework = assembly.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>().FrameworkName;
            var legacy = framework == ".NETStandard,Version=v2.0";
#if HDF_LEGACY
            Assert.IsTrue(legacy, "This run must exercise the .NET Standard assembly.");
#else
            Assert.IsFalse(legacy, "This run must exercise the modern assembly.");
#endif
            Assert.AreEqual(legacy, assembly.GetType("HDF.PInvoke.LegacyNativeLibrary") != null);
            var methods = assembly.GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static));
            var imports = methods.Count(m => m.GetCustomAttributesData().Any(a => legacy
                ? a.AttributeType.FullName == "HDF.PInvoke.LegacyImportAttribute"
                : a.AttributeType == typeof(DllImportAttribute)));

            Assert.AreEqual(843, imports);

            var expectedRuntime = Environment.GetEnvironmentVariable("HDF5_TEST_RUNTIME_MAJOR");
            if (expectedRuntime != null) Assert.AreEqual(expectedRuntime, Environment.Version.Major.ToString());

            if (legacy)
            {
                Assert.IsNull(typeof(H5).GetMethod("open").GetCustomAttribute<DllImportAttribute>());
            }
        }

        /// <summary>
        /// Checks registration, replacement and removal of a link class with a UTF-8 name.
        /// </summary>
        [TestMethod]
        public void UTF8LinkClassCanBeRegisteredReplacedAndRemoved()
        {
            var info = new H5L.class_t
            {
                version = H5L.LINK_CLASS_T_VERS,
                id = (H5L.type_t)201,
                comment = "Verknüpfung 数据",
                trav_func = (name, group, data, size, lapl, dxpl) => -1
            };

            try
            {
                Assert.IsTrue(H5L.register(ref info) >= 0);
                Assert.IsTrue(H5L.is_registered(info.id) > 0);
                info.comment = "更新";

                Assert.IsTrue(H5L.register(ref info) >= 0);
            }
            finally
            {
                Assert.IsTrue(H5L.unregister(info.id) >= 0);

                GC.KeepAlive(info);
            }

            Assert.AreEqual(0, H5L.is_registered(info.id));
        }

        /// <summary>
        /// Checks that metadata cache settings survive a native round trip.
        /// </summary>
        [TestMethod]
        public void MetadataCacheFieldsSurviveNativeRoundTrip()
        {
            var path = Path.GetTempFileName();
            var file = H5F.create(path, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);

            try
            {
                var before = new H5AC.cache_config_t(H5AC.CURR_CACHE_CONFIG_VERSION);

                Assert.IsTrue(H5F.get_mdc_config(file, ref before) >= 0);
                Assert.IsTrue((long)before.epoch_length.Value > 0);
                before.min_clean_fraction = 0.25;

                Assert.IsTrue(H5F.set_mdc_config(file, ref before) >= 0);
                var after = new H5AC.cache_config_t(H5AC.CURR_CACHE_CONFIG_VERSION);

                Assert.IsTrue(H5F.get_mdc_config(file, ref after) >= 0);
                Assert.AreEqual((long)before.epoch_length.Value, (long)after.epoch_length.Value);
                Assert.AreEqual(before.incr_mode, after.incr_mode);
                Assert.AreEqual(before.lower_hr_threshold, after.lower_hr_threshold);
                Assert.AreEqual(before.metadata_write_strategy, after.metadata_write_strategy);
                Assert.AreEqual(0.25, after.min_clean_fraction);
            }
            finally
            {
                H5F.close(file);
                File.Delete(path);
            }
        }

        /// <summary>
        /// Checks that repeated object queries return the same file number.
        /// </summary>
        [TestMethod]
        public void ObjectInfoFileNumberIsStableAcrossCalls()
        {
            var path = Path.GetTempFileName();
            var file = H5F.create(path, H5F.ACC_TRUNC);

            Assert.IsTrue(file >= 0);

            try
            {
                var first = new H5O.info_t();
                var second = new H5O.info_t();

                Assert.IsTrue(H5O.get_info(file, ref first) >= 0);
                Assert.IsTrue(H5O.get_info(file, ref second) >= 0);
                Assert.AreEqual((ulong)first.fileno.Value, (ulong)second.fileno.Value);
                Assert.AreEqual(H5O.type_t.GROUP, first.type);
                Assert.AreEqual(first.addr, second.addr);
            }
            finally
            {
                H5F.close(file);
                File.Delete(path);
            }
        }

        /// <summary>
        /// Checks that repeated error callbacks preserve native UTF-8 strings.
        /// </summary>
        [TestMethod]
        public void RepeatedUTF8ErrorCallbacksPreserveNativeStrings()
        {
            const string message = "Fehler – 数据 – δοκιμή";

            Assert.IsTrue(H5E.clear(H5E.DEFAULT) >= 0);

            try
            {
                Assert.IsTrue(H5E.push(H5E.DEFAULT, "日期.c", "prüfen", 9, H5E.ERR_CLS, H5E.NONE_MAJOR, H5E.NONE_MINOR, message) >= 0);

                for (var i = 0; i < 3; i++)
                {
                    var calls = 0;
                    H5E.walk_t callback = (uint n, ref H5E.error_t error, IntPtr data) =>
                    {
                        Assert.AreEqual(message, error.desc);
                        Assert.AreEqual("日期.c", error.file_name);
                        Assert.AreEqual("prüfen", error.func_name);
                        calls++;

                        return 0;
                    };

                    Assert.IsTrue(H5E.walk(H5E.DEFAULT, H5E.direction_t.H5E_WALK_DOWNWARD, callback, IntPtr.Zero) >= 0);
                    Assert.AreEqual(1, calls);

                    GC.KeepAlive(callback);
                }
            }
            finally
            {
                H5E.clear(H5E.DEFAULT);
            }
        }
    }
}
