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
    private static void Main(string[] args)
    {
#if NET10_0_OR_GREATER && !NATIVE_AOT
        if (args.Length == 2)
        {
            RecoverMissingPlugin(args[0], args[1]);
            return;
        }
#endif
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

#if !NETFRAMEWORK
        CheckCoreConflict();
#endif

        CheckOptions();
        RoundTrip(H5Z.filter_t.ZSTD, p => Zstandard.SetFilter(p));
        RoundTrip(H5Z.filter_t.ZSTD, p => Zstandard.SetFilter(p, -1));
        RoundTrip(H5Z.filter_t.ZSTD, p => Zstandard.SetFilter(p, 0), vector: true);
        RoundTrip(H5Z.filter_t.LZF, LZF.SetFilter);
        RoundTrip(H5Z.filter_t.LZF, LZF.SetFilter, vector: true);

        // Only LZF may bypass compression for incompressible chunks.
        RoundTrip(H5Z.filter_t.LZF, LZF.SetFilter, vector: true, random: true);
        RoundTrip(H5Z.filter_t.ZSTD, p => Zstandard.SetFilter(p), vector: true, random: true);

        CheckReregistration();
        RejectTruncatedChunk(LZF.SetFilter);
        RejectTruncatedChunk(p => Zstandard.SetFilter(p));

        Console.WriteLine($"PASS: packaged filters on {NativeDependencies.RuntimeIdentifier}");
    }

#if !NETFRAMEWORK
    /// <summary>A plugin must not bind to a different Windows core from the one providing its identifiers.</summary>
    private static void CheckCoreConflict()
    {
        if (!OperatingSystem.IsWindows()) return;

        Check(H5.open());
        var directory = Directory.CreateTempSubdirectory("hdf-filter-core-");
        string other = Path.Combine(directory.FullName, "hdf5.dll");
        IntPtr handle = IntPtr.Zero;
        try
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, "hdf5.dll"), other);
            handle = System.Runtime.InteropServices.NativeLibrary.Load(other);
            Check(LZF.Register());
            throw new InvalidOperationException("Accepted two loaded HDF5 cores.");
        }
        catch (DllNotFoundException ex) when (ex.Message.Contains("Multiple HDF5 cores", StringComparison.Ordinal))
        {
            Console.WriteLine("PASS: rejected ambiguous filter dependency");
        }
        finally
        {
            if (handle != IntPtr.Zero) System.Runtime.InteropServices.NativeLibrary.Free(handle);
            File.Delete(other);
            directory.Delete();
        }
    }
#endif

    /// <summary>After a restart, another plugin on the HDF5 search path must not replace the packaged codec.</summary>
    private static void CheckReregistration()
    {
        Check(H5Filters.RegisterAll());
        Check(H5.close());
        Check(H5.open());

        string core = NativeDependencies.LoadedDirectory ?? AppContext.BaseDirectory;
        string decoy = Path.Combine(Path.GetTempPath(), "hdf-decoy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(decoy);
        try
        {
            int copied = 0;
            foreach (string plugin in Directory.GetFiles(core, "*H5Zzstd.*"))
            {
                File.Copy(plugin, Path.Combine(decoy, Path.GetFileName(plugin)));
                copied++;
            }
            if (copied == 0) throw new FileNotFoundException($"No Zstandard plugin beside the core in {core}.");

            Check(H5PL.prepend(decoy));
            Check(Zstandard.Register());

            using (var process = System.Diagnostics.Process.GetCurrentProcess())
                foreach (System.Diagnostics.ProcessModule module in process.Modules)
                    if (module.FileName?.Contains(Path.GetFileName(decoy)) == true)
                        throw new InvalidOperationException($"Loaded {module.FileName} instead of the packaged filter.");
        }
        finally
        {
            Check(H5.close());
            Directory.Delete(decoy, recursive: true);
        }
        Console.WriteLine("PASS: kept the packaged filter after a restart");
    }

#if NET10_0_OR_GREATER && !NATIVE_AOT
    /// <summary>Start a new process with a clean application directory missing only the Zstandard decoder.</summary>
    private static void CheckMissingPlugin(string path)
    {
        string source = AppContext.BaseDirectory;
        string plugin = Directory.GetFiles(source, "*H5Zzstd.*")[0];
        var directory = Directory.CreateTempSubdirectory("hdf-retry-");
        try
        {
            foreach (string file in Directory.GetFiles(source))
            {
                if (file != plugin) File.Copy(file, Path.Combine(directory.FullName, Path.GetFileName(file)));
            }

            var start = new System.Diagnostics.ProcessStartInfo("dotnet") { UseShellExecute = false, WorkingDirectory = directory.FullName };
            start.ArgumentList.Add(Path.Combine(directory.FullName, "Consumer.dll"));
            start.ArgumentList.Add(path);
            start.ArgumentList.Add(plugin);
            using var child = System.Diagnostics.Process.Start(start);
            child.WaitForExit();
            if (child.ExitCode != 0) throw new InvalidOperationException("Missing filter recovery failed.");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Registration can be retried after installing the missing decoder in the running process.</summary>
    private static unsafe void RecoverMissingPlugin(string path, string plugin)
    {
        Check(H5PL.set_loading_state(0));
        Check(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero));
        long file = Check(H5F.open(path, H5F.ACC_RDONLY));
        long dataset = Check(H5D.open(file, "values"));
        int* data = stackalloc int[67 * 65];
        if (H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)data) >= 0)
            throw new InvalidDataException("Decoded a mandatory compressed chunk without the filter.");

        try
        {
            Check(Zstandard.Register());
            throw new InvalidOperationException("Registered a missing plugin.");
        }
        catch (DllNotFoundException)
        {
            File.Copy(plugin, Path.Combine(AppContext.BaseDirectory, Path.GetFileName(plugin)));
        }

        Check(Zstandard.Register());
        Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)data));
        for (int i = 0; i < 67 * 65; i++)
            if (data[i] != i / 128 - 10) throw new InvalidDataException("Incorrect recovered data.");

        Check(H5D.close(dataset));
        Check(H5F.close(file));
        Check(H5.close());
        Console.WriteLine("PASS: missing decoder recovered after installation");
    }
#endif

    /// <summary>Invalid parameters must leave the pipeline unchanged.</summary>
    private static void CheckOptions()
    {
        long p = Check(H5P.create(H5P.DATASET_CREATE));
        foreach (int level in new[] { -131073, 23 })
        {
            try
            {
                Zstandard.SetFilter(p, level);
                throw new InvalidOperationException("Accepted invalid options.");
            }
            catch (ArgumentOutOfRangeException)
            {
                if (H5P.get_nfilters(p) != 0) throw new InvalidOperationException("Modified pipeline.");
            }
        }
        Check(H5P.close(p));
    }

    /// <summary>Verify that each decoder reports an invalid compressed chunk as an HDF5 read failure.</summary>
    private static unsafe void RejectTruncatedChunk(Func<long, int> configure)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".h5");
        try
        {
            long file = Check(H5F.create(path, H5F.ACC_EXCL));
            ulong[] shape = { 64 };
            long space = Check(H5S.create_simple(1, shape, null));
            long dcpl = Check(H5P.create(H5P.DATASET_CREATE));
            Check(H5P.set_chunk(dcpl, 1, shape));
            Check(configure(dcpl));
            long dataset = Check(H5D.create(file, "values", H5T.NATIVE_INT, space, H5P.DEFAULT, dcpl));

            // Bypass the encoder. A single byte is incomplete for either format.
            byte incomplete = 0;
            Check(H5D.write_chunk(dataset, H5P.DEFAULT, 0, new ulong[] { 0 }, (IntPtr)1, (IntPtr)(&incomplete)));

            Check(H5D.close(dataset));
            Check(H5P.close(dcpl));
            Check(H5S.close(space));

            dataset = Check(H5D.open(file, "values"));
            Check(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero));
            int* buffer = stackalloc int[64];
            if (H5D.read(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)buffer) >= 0)
                throw new InvalidDataException("Accepted a truncated compressed chunk.");
            if (H5E.get_num(H5E.DEFAULT).ToInt64() <= 0) throw new InvalidOperationException("Missing decoder error.");

            // Replacing a complete chunk must recover without trying to decode the old payload.
            for (int i = 0; i < 64; i++) buffer[i] = 100 + i;
            Check(H5D.write(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)buffer));
            Check(H5D.close(dataset));
            dataset = Check(H5D.open(file, "values"));
            for (int i = 0; i < 64; i++) buffer[i] = 0;
            Check(H5D.read(dataset, H5T.NATIVE_INT, 0, 0, 0, (IntPtr)buffer));
            for (int i = 0; i < 64; i++)
                if (buffer[i] != 100 + i) throw new InvalidDataException("Chunk replacement failed.");

            Check(H5D.close(dataset));
            Check(H5F.close(file));
        }
        finally
        {
            Check(H5.close());
            File.Delete(path);
        }
    }

    /// <summary>Exercise vectors and matrices with partial edge chunks.</summary>
    private static unsafe void RoundTrip(H5Z.filter_t id, Func<long, int> configure, bool vector = false, bool random = false)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".h5");
        var data = new int[67 * 65];
        for (int i = 0; i < data.Length; i++) data[i] = i / 128 - 10;

        if (random)
        {
            var bytes = new byte[data.Length * sizeof(int)];
            new Random(1234).NextBytes(bytes);
            Buffer.BlockCopy(bytes, 0, data, 0, bytes.Length);
        }

        try
        {
            long file = Check(H5F.create(path, H5F.ACC_EXCL));
            ulong[] dimensions = vector ? new ulong[] { (ulong)data.Length } : new ulong[] { 67, 65 };
            ulong[] chunks = vector ? new ulong[] { 1024 } : new ulong[] { 33, 33 };
            long space = Check(H5S.create_simple(dimensions.Length, dimensions, null));
            long dcpl = Check(H5P.create(H5P.DATASET_CREATE));
            Check(H5P.set_chunk(dcpl, chunks.Length, chunks));
            Check(configure(dcpl));
            uint capabilities = 0;
            Check(H5Z.get_filter_info(id, ref capabilities));
            const uint required = H5Z.CONFIG_ENCODE_ENABLED | H5Z.CONFIG_DECODE_ENABLED;
            if ((capabilities & required) != required || H5P.get_nfilters(dcpl) != 1)
                throw new InvalidOperationException($"Missing encoder or decoder for {id}.");

            long dataset = Check(H5D.create(file, "values", H5T.NATIVE_INT, space, H5P.DEFAULT, dcpl));
            fixed (int* p = data)
                Check(H5D.write(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
            Check(H5D.close(dataset));
            Check(H5P.close(dcpl));
            Check(H5S.close(space));
            Check(H5F.close(file));

            Check(H5Z.unregister(id));
            Check(H5Filters.RegisterAll());
            Check(H5.close());

#if NET10_0_OR_GREATER && !NATIVE_AOT
            if (id == H5Z.filter_t.ZSTD && vector && !random) CheckMissingPlugin(path);
#endif
            // A new HDF5 instance needs the registration even when the module remains loaded.
            Check(H5Filters.RegisterAll());
            Check(H5Filters.RegisterAll());
            file = Check(H5F.open(path, H5F.ACC_RDONLY));
            dataset = Check(H5D.open(file, "values"));

            // Verify the on-disk ID and whether incompressible chunks may bypass this filter.
            long pipeline = Check(H5D.get_create_plist(dataset));
            uint flags = 0;
            IntPtr count = IntPtr.Zero;
            Check(H5P.get_filter_by_id(pipeline, id, ref flags, ref count, null, IntPtr.Zero, null, ref capabilities));
            bool optional = id == H5Z.filter_t.LZF;
            if (((flags & H5Z.FLAG_OPTIONAL) != 0) != optional)
                throw new InvalidDataException($"Unexpected pipeline flags for {id}.");

            Check(H5P.close(pipeline));

            // Bit zero records whether the first chunk skipped the only filter in the pipeline.
            uint mask = 0;
            ulong address = 0, size = 0;
            Check(H5D.get_chunk_info_by_coord(dataset, new ulong[dimensions.Length], ref mask, ref address, ref size));
            if (size == 0 || mask != (optional && random ? 1u : 0u))
                throw new InvalidDataException($"Unexpected first chunk for {id}: mask {mask}, size {size}.");

            ulong stored = H5D.get_storage_size(dataset);
            if (stored == 0 || (!random && stored >= (ulong)data.Length * sizeof(int)))
                throw new InvalidDataException($"Unexpected {id} size: {stored} bytes.");

            var actual = new int[data.Length];
            fixed (int* p = actual)
                Check(H5D.read(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));

            Check(H5D.close(dataset));
            Check(H5F.close(file));

            for (int i = 0; i < data.Length; i++)
                if (actual[i] != data[i]) throw new InvalidDataException($"{id} mismatch at {i}.");
        }
        finally
        {
            Check(H5.close());
            File.Delete(path);
        }
    }
}
