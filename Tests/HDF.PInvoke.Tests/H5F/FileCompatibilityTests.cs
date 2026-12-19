using System;
using System.IO;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Reads independent C fixtures and checks files written with explicit format bounds.</summary>
    [TestClass]
    [TestCategory("H5F")]
    public unsafe class FileCompatibilityTests
    {
        /// <summary>Reads a file created by the indicated upstream release with its latest format.</summary>
        [TestMethod]
        [DataRow("1_8_22")]
        [DataRow("1_10_8")]
        [DataRow("1_14_3")]
        public void NativeFixture(string release) =>
            Verify(Path.Combine(AppContext.BaseDirectory, "Data", release + ".h5"));

        /// <summary>Verifies explicit file bounds and exchanges V110 output with separate reader processes.</summary>
        [TestMethod]
        [DataRow(H5F.libver_t.V110)]
        [DataRow(H5F.libver_t.LATEST)]
        public void FormatBounds(H5F.libver_t bound)
        {
            var path = Path.GetTempFileName();
            try
            {
                long access = H5P.create(H5P.FILE_ACCESS);
                try
                {
                    Check(H5P.set_libver_bounds(access, bound, bound));
                    H5F.libver_t low = default, high = default;
                    Check(H5P.get_libver_bounds(access, ref low, ref high));
                    Assert.AreEqual(bound, low);
                    Assert.AreEqual(bound, high);
                    Write(path, access);
                }
                finally { Check(H5P.close(access)); }

                Verify(path);
                var exchange = Environment.GetEnvironmentVariable("HDF5_TEST_EXCHANGE");
                if (bound == H5F.libver_t.V110 && !string.IsNullOrEmpty(exchange))
                {
#if HDF_LEGACY
                    const string own = "legacy.h5", other = "modern.h5";
#else
                    const string own = "modern.h5", other = "legacy.h5";
#endif
                    File.Copy(path, Path.Combine(exchange, own), true);
                    if (File.Exists(Path.Combine(exchange, other)))
                    {
                        Verify(Path.Combine(exchange, other));
                        File.WriteAllText(Path.Combine(exchange, own + ".verified"), other);
                    }
                }
            }
            finally { File.Delete(path); }
        }

        /// <summary>Writes the same logical records as the C fixture generator.</summary>
        private static void Write(string path, long access)
        {
            long file = H5F.create(path, H5F.ACC_TRUNC, H5P.DEFAULT, access);
            long space = H5S.create_simple(2, new ulong[] { 2, 3 }, null);
            long data = H5D.create(file, "data", H5T.STD_I32BE, space);
            long scalar = H5S.create(H5S.class_t.SCALAR);
            long type = H5T.copy(H5T.C_S1);
            try
            {
                int* values = stackalloc int[] { -3, 0, 5, 101, 1000, 65537 };
                Check(H5D.write(data, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)values));
                Check(H5T.set_size(type, (IntPtr)7));
                long attribute = H5A.create(data, "label", type, scalar);
                try
                {
                    fixed (byte* label = Encoding.ASCII.GetBytes("sensor\0"))
                        Check(H5A.write(attribute, type, (IntPtr)label));
                }
                finally { Check(H5A.close(attribute)); }
            }
            finally
            {
                Check(H5T.close(type));
                Check(H5S.close(scalar));
                Check(H5D.close(data));
                Check(H5S.close(space));
                Check(H5F.close(file));
            }
        }

        /// <summary>Validates shape, values and label before releasing the file.</summary>
        private static void Verify(string path)
        {
            long file = H5F.open(path, H5F.ACC_RDONLY);
            Assert.IsTrue(file >= 0, path);
            long data = H5D.open(file, "data");
            long space = H5D.get_space(data);
            long attribute = H5A.open(data, "label");
            long type = H5A.get_type(attribute);
            long scalar = H5A.get_space(attribute);
            try
            {
                ulong[] shape = new ulong[2];
                Assert.AreEqual(2, H5S.get_simple_extent_dims(space, shape, null));
                CollectionAssert.AreEqual(new ulong[] { 2, 3 }, shape);
                int[] values = new int[6];
                fixed (int* p = values)
                    Check(H5D.read(data, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)p));
                CollectionAssert.AreEqual(new[] { -3, 0, 5, 101, 1000, 65537 }, values);
                Assert.AreEqual(1L, H5S.get_simple_extent_npoints(scalar));
                Assert.AreEqual((IntPtr)7, H5T.get_size(type));
                byte[] label = new byte[7];
                fixed (byte* p = label)
                    Check(H5A.read(attribute, type, (IntPtr)p));
                Assert.AreEqual("sensor\0", Encoding.ASCII.GetString(label));
            }
            finally
            {
                Check(H5S.close(scalar));
                Check(H5T.close(type));
                Check(H5A.close(attribute));
                Check(H5S.close(space));
                Check(H5D.close(data));
                Check(H5F.close(file));
            }
        }
    }
}
