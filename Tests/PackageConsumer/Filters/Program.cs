using System;
using System.IO;
using System.Runtime.CompilerServices;
using HDF.PInvoke;
using HDF.PInvoke.Filters;

/// <summary>Verifies registration, persistence and recovery with only the packaged libraries.</summary>
internal static class Program
{
    /// <summary>Checks native statuses and identifiers before reuse.</summary>
    private static long Check(long result)
    {
        if (result < 0) throw new InvalidOperationException("HDF5 operation failed.");
        return result;
    }

    /// <summary>Writes compressed chunks and verifies the data after restarting HDF5.</summary>
    private static unsafe void Main()
    {
#if NATIVE_AOT
        if (RuntimeFeature.IsDynamicCodeSupported) throw new InvalidOperationException("Expected NativeAOT.");
#endif
#if LEGACY_FILTERS || NETFRAMEWORK
        foreach (var assembly in new[] { typeof(H5).Assembly, typeof(Zstandard).Assembly })
        {
            var target = (System.Runtime.Versioning.TargetFrameworkAttribute)Attribute.GetCustomAttribute(
                assembly, typeof(System.Runtime.Versioning.TargetFrameworkAttribute));
            if (target?.FrameworkName != ".NETStandard,Version=v2.0") throw new InvalidOperationException("Expected legacy assets.");
        }
#endif
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".h5");
        var data = new int[4096];
        for (int i = 0; i < data.Length; i++) data[i] = i / 32;

        try
        {
            long file = Check(H5F.create(path, H5F.ACC_EXCL));
            long space = Check(H5S.create_simple(1, new ulong[] { (ulong)data.Length }, null));
            long dcpl = Check(H5P.create(H5P.DATASET_CREATE));
            Check(H5P.set_chunk(dcpl, 1, new ulong[] { 1024 }));
            foreach (int level in new[] { -131073, 23 })
            {
                try
                {
                    Zstandard.SetFilter(dcpl, level);
                    throw new InvalidOperationException("Accepted an invalid compression level.");
                }
                catch (ArgumentOutOfRangeException error) when (error.ParamName == "level")
                {
                    // Range validation must run before modifying the property list.
                }
            }

            Check(Zstandard.SetFilter(dcpl));
            long dataset = Check(H5D.create(file, "values", H5T.NATIVE_INT, space, H5P.DEFAULT, dcpl));
            fixed (int* p = data)
                Check(H5D.write(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
            Check(H5D.close(dataset));
            Check(H5P.close(dcpl));
            Check(H5S.close(space));
            Check(H5F.close(file));

            Check(H5Z.unregister(H5Z.filter_t.ZSTD));
            Check(Zstandard.Register());
            Check(H5.close());

            // A new HDF5 instance needs the registration even when the module remains loaded.
            Check(Zstandard.Register());
            Check(Zstandard.Register());
            file = Check(H5F.open(path, H5F.ACC_RDONLY));
            dataset = Check(H5D.open(file, "values"));
            ulong stored = H5D.get_storage_size(dataset);
            if (stored == 0 || stored >= (ulong)data.Length * sizeof(int))
                throw new InvalidDataException("Expected compressed chunks.");

            var actual = new int[data.Length];
            fixed (int* p = actual)
                Check(H5D.read(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
            Check(H5D.close(dataset));
            Check(H5F.close(file));
            for (int i = 0; i < data.Length; i++)
                if (actual[i] != data[i]) throw new InvalidDataException($"Mismatch at {i}.");

            Console.WriteLine($"PASS: Zstandard round trip on {NativeDependencies.RuntimeIdentifier} ({stored} bytes)");
        }
        finally
        {
            Check(H5.close());
            File.Delete(path);
        }
    }
}
