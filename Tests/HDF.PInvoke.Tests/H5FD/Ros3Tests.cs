using System;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Exercises the optional driver without credentials or network requests.</summary>
    [TestClass]
    [TestCategory("H5FD")]
    public class Ros3Tests
    {
        /// <summary>Checks the C boolean and inline arrays against the native ROS3 layout.</summary>
        [TestMethod]
        public unsafe void ConfigurationLayout()
        {
            Assert.AreEqual(296, sizeof(H5FD.ros3_fapl_t));
            Assert.AreEqual(5, Marshal.OffsetOf<H5FD.ros3_fapl_t>("aws_region").ToInt32());
            Assert.AreEqual(38, Marshal.OffsetOf<H5FD.ros3_fapl_t>("secret_id").ToInt32());
            Assert.AreEqual(167, Marshal.OffsetOf<H5FD.ros3_fapl_t>("secret_key").ToInt32());
        }

        /// <summary>Rejects malformed C fields before resolving optional driver exports.</summary>
        [TestMethod]
        public unsafe void InvalidConfiguration()
        {
            var config = new H5FD.ros3_fapl_t { authenticate = 2 };
            Assert.ThrowsExactly<ArgumentException>(() => H5P.set_fapl_ros3(0, ref config));

            config.authenticate = 0;
            var malformed = new H5FD.ros3_fapl_t();
            for (int i = 0; i <= H5FD.ROS3_MAX_REGION_LEN; i++) malformed.aws_region[i] = 1;
            config = malformed;

            Assert.ThrowsExactly<ArgumentException>(() => H5P.set_fapl_ros3(0, ref config));
        }

        /// <summary>Checks optional exports, bounded buffers and token ownership on copied lists.</summary>
        [TestMethod]
        public void FileAccessProperties()
        {
            bool enabled = Environment.GetEnvironmentVariable("HDF5_TEST_ROS3") == "1";
            Assert.AreEqual(enabled, H5FD.is_ros3_available());
            using var f = new TestFile();
            long access = f.List(H5P.FILE_ACCESS);
            var config = new H5FD.ros3_fapl_t { version = H5FD.CURR_ROS3_FAPL_T_VERSION };
            if (!enabled)
            {
                Assert.ThrowsExactly<PlatformNotSupportedException>(() => H5P.set_fapl_ros3(access, ref config));
                Assert.ThrowsExactly<PlatformNotSupportedException>(() => H5P.get_fapl_ros3_endpoint(access, new byte[8]));
                Assert.IsTrue(H5P.get_driver(access) >= 0);
                return;
            }

            Check(H5P.set_fapl_ros3(access, ref config));
            Check(H5P.get_fapl_ros3(access, out var actual));
            Assert.AreEqual(config.version, actual.version);
            Assert.AreEqual(config.authenticate, actual.authenticate);

            Check(H5P.set_fapl_ros3_block_caching(access, 4096, 32768, false));
            Check(H5P.get_fapl_ros3_block_caching(access, out var block, out var cache, out var locked));
            Assert.AreEqual((nuint)4096, block);
            Assert.AreEqual((nuint)32768, cache);
            Assert.IsFalse(locked);

            const string endpoint = "https://s3.example.org";
            Assert.ThrowsExactly<EncoderFallbackException>(() => H5P.set_fapl_ros3_endpoint(access, "bad\ud800"));
            Assert.ThrowsExactly<EncoderFallbackException>(() => H5P.set_fapl_ros3_token(access, "bad\ud800"));
            Check(H5P.set_fapl_ros3_endpoint(access, endpoint));
            var buffer = new byte[64];
            Check(H5P.get_fapl_ros3_endpoint(access, buffer));
            Assert.AreEqual(endpoint, Encoding.UTF8.GetString(buffer).TrimEnd('\0'));
            Assert.ThrowsExactly<ArgumentException>(() => H5P.get_fapl_ros3_endpoint(access, Array.Empty<byte>()));
            Assert.ThrowsExactly<ArgumentException>(() => H5P.set_fapl_ros3_endpoint(access, "abc\0def"));

            Assert.IsTrue(H5P.get_fapl_ros3_token(access, buffer) < 0);
            CollectionAssert.AreEqual(new byte[buffer.Length], buffer);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => H5P.set_fapl_ros3_token(access, new string('é', 2049)));
            Check(H5P.set_fapl_ros3_token(access, "abc"));
            long copy = f.Own(H5P.copy(access), H5P.close);
            Assert.ThrowsExactly<InvalidOperationException>(() => H5P.set_fapl_ros3_token(copy, "longer"));
            var token = new byte[3];
            Check(H5P.get_fapl_ros3_token(copy, token));
            CollectionAssert.AreEqual(new byte[] { 97, 98, 0 }, token);
        }
    }
}
