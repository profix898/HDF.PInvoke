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
using System.IO;

using HDF.PInvoke;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>Creates shared HDF5 fixtures and configures error reporting.</summary>
    internal static class Utilities
    {
        /// <summary>A reproducible invalid identifier distinct from the usual -1 error result.</summary>
        internal static readonly long InvalidId = -1024;

        /// <summary>Suppresses native diagnostics during intentional failure cases.</summary>
        internal static void DisableErrorPrinting() =>
            TestFile.Check(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero));

        /// <summary>Creates a core-driver file that grows in 64 KiB increments.</summary>
        internal static long CreateMemoryFile(out string fileName,
            H5F.libver_t version = H5F.libver_t.LATEST, bool backingStore = false) =>
            CreateFile(out fileName, version, H5F.ACC_TRUNC,
                access => H5P.set_fapl_core(access, new IntPtr(65536), (byte)(backingStore ? 1 : 0)));

        /// <summary>Creates a disk file with optional single-writer multiple-reader access.</summary>
        internal static long CreateDiskFile(out string fileName, bool swmr) =>
            CreateFile(out fileName, H5F.libver_t.LATEST, swmr ? H5F.ACC_TRUNC | H5F.ACC_SWMR_WRITE : H5F.ACC_TRUNC,
                access => H5P.set_fclose_degree(access, H5F.close_degree_t.STRONG));

        /// <summary>Returns a caller-owned file and releases the temporary access list even if setup fails.</summary>
        private static long CreateFile(out string fileName, H5F.libver_t version, uint flags, Func<long, int> configure)
        {
            fileName = Path.Combine(Path.GetTempPath(), "hdf-test-" + Guid.NewGuid().ToString("N") + ".h5");
            var access = H5P.create(H5P.FILE_ACCESS);
            Assert.IsTrue(access >= 0, "H5P.create failed.");

            try
            {
                TestFile.Check(H5P.set_libver_bounds(access, version));
                TestFile.Check(configure(access));

                var file = H5F.create(fileName, flags, H5P.DEFAULT, access);
                Assert.IsTrue(file >= 0, "H5F.create failed.");
                return file;
            }
            finally
            {
                TestFile.Check(H5P.close(access));
            }
        }
    }
}
