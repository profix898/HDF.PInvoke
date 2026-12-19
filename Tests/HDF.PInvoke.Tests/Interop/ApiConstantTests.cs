using System;
using System.IO;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>Checks managed constants and enum values against the native HDF5 2.3 headers.</summary>
    [TestClass]
    [TestCategory("Interop")]
    public class ApiConstantTests
    {
        /// <summary>Checks the transfer property and process-wide worker controls introduced in HDF5 2.3.</summary>
        [TestMethod]
        public void InternalThreadControlsRoundTrip()
        {
            var transfer = H5P.create(H5P.DATASET_XFER);

            Assert.IsTrue(transfer >= 0);

            try
            {
                Assert.IsTrue(H5P.get_io_threads(transfer, out var enabled) >= 0);
                Assert.AreEqual((byte)1, enabled);
                Assert.IsTrue(H5P.set_io_threads(transfer, 0) >= 0);
                Assert.IsTrue(H5P.get_io_threads(transfer, out enabled) >= 0);
                Assert.AreEqual((byte)0, enabled);
                Assert.IsTrue(H5TS.set_internal_threads(2) >= 0);
            }
            finally
            {
                H5TS.set_internal_threads(0);

                H5P.close(transfer);
            }
        }

        /// <summary>Checks plugin categories and loading masks match H5PLpublic.h.</summary>
        [TestMethod]
        public void PluginTypesMatchNativeValues()
        {
            Assert.AreEqual(-1, (int)H5PL.type_t.TYPE_ERROR);
            Assert.AreEqual(0, (int)H5PL.type_t.TYPE_FILTER);
            Assert.AreEqual(1, (int)H5PL.type_t.TYPE_VOL);
            Assert.AreEqual(2, (int)H5PL.type_t.TYPE_VFD);
            Assert.AreEqual(3, (int)H5PL.type_t.TYPE_NONE);
            Assert.AreEqual(0x0002, H5PL.VOL_PLUGIN);
            Assert.AreEqual(0x0004, H5PL.VFD_PLUGIN);
        }

        /// <summary>Checks corrected enum names keep their native values and defaults are reachable without an instance.</summary>
        [TestMethod]
        public void CorrectedNamesAndDefaults()
        {
            Assert.AreEqual(4, (int)H5T.order_t.NONE);
            Assert.AreEqual(15, (int)H5T.cset_t.RESERVED_15);
            Assert.AreEqual(3, (int)H5F.fspace_strategy_t.NONE);
            Assert.AreEqual(4, (int)H5F.fspace_strategy_t.NTYPES);
            Assert.AreEqual(new IntPtr(-1), H5D.CACHE_NBYTES_DEFAULT);
            Assert.AreEqual(new IntPtr(-1), H5D.CACHE_NSLOTS_DEFAULT);
            Assert.AreEqual(0UL, H5F.FAMILY_DEFAULT);
        }

        /// <summary>Checks a null builder queries the attribute name length instead of failing.</summary>
        [TestMethod]
        public void AttributeNameLengthQueryAcceptsNullBuilder()
        {
            var path = Path.Combine(Path.GetTempPath(), "attribute-name-" + Guid.NewGuid() + ".h5");
            var file = H5F.create(path, H5F.ACC_TRUNC);
            var space = H5S.create(H5S.class_t.SCALAR);
            var attribute = H5A.create(file, "name", H5T.NATIVE_INT, space);

            try
            {
                Assert.IsTrue(attribute >= 0);
                Assert.AreEqual(4L, H5A.get_name(attribute, new IntPtr(64), (StringBuilder)null).ToInt64());
                Assert.AreEqual(4L, H5A.get_name_by_idx(file, ".", H5.index_t.NAME, H5.iter_order_t.INC, 0, (StringBuilder)null, new IntPtr(64)).ToInt64());
                var name = new StringBuilder();

                Assert.AreEqual(4L, H5A.get_name(attribute, new IntPtr(64), name).ToInt64());
                Assert.AreEqual("name", name.ToString());
            }
            finally
            {
                H5A.close(attribute);
                H5S.close(space);
                H5F.close(file);
                File.Delete(path);
            }
        }
    }
}
