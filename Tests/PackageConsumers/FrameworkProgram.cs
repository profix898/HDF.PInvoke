using System;
using System.IO;
using System.Runtime.InteropServices;
using HDF.PInvoke;

/// <summary>
/// Validates the packaged .NET Standard bindings on the .NET Framework runtime.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Runs the requested Framework loader scenario and returns a process success or failure code.
    /// </summary>
    private static int Main(string[] args)
    {
        try
        {
            var expectedRid = Environment.GetEnvironmentVariable("HDF5_EXPECTED_RID");
            if (expectedRid != null && NativeDependencies.RuntimeIdentifier != expectedRid)
            {
                throw new InvalidOperationException("Unexpected Framework process architecture: " + NativeDependencies.RuntimeIdentifier);
            }

            if (args.Length > 1 || (args.Length == 1 && Array.IndexOf(new[] { "--configure-first", "--missing-direct", "--dont-atexit", "--implicit-close", "--appcontext", "--recover-loader" }, args[0]) < 0))
            {
                throw new ArgumentException("Unknown package consumer scenario.");
            }

            if (args.Length == 1 && args[0] == "--implicit-close")
            {
                Check(H5.atclose(_ => Console.WriteLine("PASS: HDF5 closed during managed process exit"), IntPtr.Zero));
                return 0;
            }

            if (args.Length == 1 && args[0] == "--appcontext")
            {
                AppDomain.CurrentDomain.SetData(NativeDependencies.NativePathSetting, Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
                try { H5.open(); }
                catch (DllNotFoundException) { return 0; }
                throw new InvalidOperationException("The AppDomain path override was ignored.");
            }

            if (args.Length == 1 && args[0] == "--recover-loader")
            {
                NativeDependencies.Configure(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

                try
                {
                    H5.open();
                    throw new InvalidOperationException("The missing native directory was accepted.");
                }
                catch (DllNotFoundException)
                {
                    var directory = AppDomain.CurrentDomain.BaseDirectory;
                    var rid = NativeDependencies.RuntimeIdentifier;
                    if (!File.Exists(Path.Combine(directory, rid.StartsWith("win-") ? "hdf5.dll" : rid.StartsWith("osx-") ? "libhdf5.dylib" : "libhdf5.so")))
                    {
                        directory = Path.Combine(directory, "runtimes", rid, "native");
                    }

                    NativeDependencies.Configure(directory);
                }
            }

            if (args.Length == 1 && args[0] == "--configure-first")
            {
                NativeDependencies.Configure(AppDomain.CurrentDomain.BaseDirectory);
            }

            if (args.Length == 1 && args[0] == "--missing-direct")
            {
                string missing = Path.Combine(Path.GetTempPath(), "missing-hdf-" + Guid.NewGuid());
                NativeDependencies.Configure(missing);

                try
                {
                    H5.open();
                }
                catch (Exception error)
                {
                    while (error is TypeInitializationException && error.InnerException != null)
                    {
                        error = error.InnerException;
                    }

                    if (error is DllNotFoundException && error.Message.Contains(missing))
                    {
                        Console.WriteLine("PASS: Framework direct call obeys explicit path without fallback");

                        return 0;
                    }

                    throw;
                }

                throw new Exception("Missing private library unexpectedly loaded.");
            }

            if (args.Length == 1 && args[0] == "--dont-atexit" && H5.dont_atexit() != 0)
            {
                throw new Exception("Early shutdown opt-out failed.");
            }

            uint major = 0, minor = 0, patch = 0;
            Check(H5.get_libversion(ref major, ref minor, ref patch));

            if (major != 2 || minor != 3)
            {
                throw new Exception("Wrong native version.");
            }

            if (typeof(H5).Assembly.GetType("HDF.PInvoke.LegacyNativeLibrary") == null)
            {
                throw new Exception("Framework must select the .NET Standard assembly.");
            }

            RoundTrip(szip: false);
            RoundTrip(szip: true);

            if (H5.dont_atexit() >= 0)
            {
                throw new Exception("Late shutdown opt-out succeeded.");
            }

            Console.WriteLine("PASS: Framework selects netstandard2.0; UTF-8 attributes, callbacks, Deflate, SZIP, high-level append and shutdown");

            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);

            return 1;
        }
    }

    /// <summary>
    /// Rejects negative HDF5 status codes during package validation.
    /// </summary>
    private static void Check(long status)
    {
        if (status < 0)
        {
            throw new Exception("HDF5 operation failed.");
        }
    }

    /// <summary>Stores variable-length UTF-8 metadata for verification after reopening the file.</summary>
    private static void WriteLabel(long dataset)
    {
        long type = -1, space = -1, attribute = -1, vector = -1, labels = -1;

        try
        {
            Check(type = H5T.create_variable_utf8_string());
            Check(space = H5S.create(H5S.class_t.SCALAR));
            Check(attribute = H5A.create(dataset, "label", type, space));
            Check(H5A.write_utf8_string(attribute, "Température 温度"));

            Check(vector = H5S.create_simple(1, new ulong[] { 3 }, null));
            Check(labels = H5A.create(dataset, "labels", type, vector));
            Check(H5A.write_utf8_strings(labels, new string[] { null, "", "東京 🌍" }));
        }
        finally
        {
            if (labels >= 0) H5A.close(labels);
            if (vector >= 0) H5S.close(vector);
            if (attribute >= 0) H5A.close(attribute);
            if (space >= 0) H5S.close(space);
            if (type >= 0) H5T.close(type);
        }
    }

    /// <summary>Checks native callback dispatch and string ownership through the legacy bindings.</summary>
    private static void VerifyLabel(long dataset)
    {
        ulong index = 0;
        int visits = 0;

        Check(H5A.iterate(dataset, H5.index_t.NAME, H5.iter_order_t.INC, ref index,
            (long location, IntPtr name, ref H5A.info_t info, IntPtr state) =>
            {
                if (Marshal.PtrToStringAnsi(name) == "label")
                {
                    visits++;
                }

                return 0;
            }, IntPtr.Zero));

        if (visits != 1)
        {
            throw new InvalidDataException("Expected one attribute callback.");
        }

        long attribute = H5A.open(dataset, "label");
        Check(attribute);

        try
        {
            Check(H5A.read_utf8_string(attribute, out var label));
            if (label != "Température 温度")
            {
                throw new InvalidDataException("UTF-8 attribute mismatch.");
            }
        }
        finally
        {
            H5A.close(attribute);
        }

        long labels = H5A.open(dataset, "labels");
        Check(labels);
        try
        {
            Check(H5A.read_utf8_strings(labels, out var values));
            if (values.Length != 3 || values[0] != null || values[1] != "" || values[2] != "東京 🌍")
            {
                throw new InvalidDataException("UTF-8 array mismatch.");
            }
        }
        finally
        {
            H5A.close(labels);
        }
    }

    /// <summary>
    /// Appends and reopens compressed integer data with UTF-8 metadata through the packaged core and high-level libraries.
    /// </summary>
    private static void RoundTrip(bool szip)
    {
        const int count = 1024;
        string path = Path.Combine(Path.GetTempPath(), "legacy-hdf-" + Guid.NewGuid() + ".h5");
        long file = -1, space = -1, properties = -1, dataset = -1;
        GCHandle buffer = default;

        try
        {
            Check(file = H5F.create(path, H5F.ACC_EXCL));
            TransitiveBridge.ReadCIntegers(file);

            Check(space = H5S.create_simple(1, new ulong[] { 0 }, new ulong[] { H5S.UNLIMITED }));
            Check(properties = H5P.create(H5P.DATASET_CREATE));
            Check(H5P.set_chunk(properties, 1, new ulong[] { 256 }));
            Check(szip ? H5P.set_szip(properties, H5Z.SZIP_NN_OPTION_MASK, 8) : H5P.set_deflate(properties, 6));

            Check(dataset = H5D.create(file, "données_数据", H5T.NATIVE_INT, space, H5P.DEFAULT, properties));
            WriteLabel(dataset);

            var values = new int[count];
            for (int i = 0; i < count; i++)
            {
                values[i] = i / 32 - 16;
            }

            buffer = GCHandle.Alloc(values, GCHandleType.Pinned);
            Check(H5DO.append(dataset, H5P.DEFAULT, 0, (IntPtr)count, H5T.NATIVE_INT, buffer.AddrOfPinnedObject()));
            Check(H5D.close(dataset));
            dataset = -1;

            Check(H5F.close(file));
            file = -1;

            Check(file = H5F.open(path, H5F.ACC_RDONLY));
            Check(dataset = H5D.open(file, "données_数据"));
            VerifyLabel(dataset);

            // An optional filter can be skipped. Require actual compression on this repetitive input.
            ulong stored = H5D.get_storage_size(dataset);
            if (stored == 0 || stored >= count * sizeof(int))
            {
                throw new InvalidDataException(szip ? "SZIP compression failed." : "Deflate compression failed.");
            }

            Array.Clear(values, 0, values.Length);
            Check(H5D.read(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, buffer.AddrOfPinnedObject()));

            for (int i = 0; i < count; i++)
            {
                if (values[i] != i / 32 - 16)
                {
                    throw new InvalidDataException($"Dataset mismatch at index {i}.");
                }
            }
        }
        finally
        {
            if (buffer.IsAllocated)
            {
                buffer.Free();
            }

            if (dataset >= 0)
            {
                H5D.close(dataset);
            }

            if (properties >= 0)
            {
                H5P.close(properties);
            }

            if (space >= 0)
            {
                H5S.close(space);
            }

            if (file >= 0)
            {
                H5F.close(file);
            }

            File.Delete(path);
        }
    }
}
