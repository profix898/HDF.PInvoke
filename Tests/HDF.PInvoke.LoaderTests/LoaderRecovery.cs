using System;
using System.IO;
using HDF.PInvoke;

/// <summary>Checks first-use failures and retries in the same process across all consumer runtimes.</summary>
internal static class LoaderRecovery
{
    /// <summary>Exercises a typed import and an exported identifier before any direct H5.open call.</summary>
    internal static void Verify()
    {
        var missing = Path.Combine(Path.GetTempPath(), "missing-hdf-" + Guid.NewGuid());
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".h5");

#if BUNDLED_JIT
        // Clearing the override lets the runtime find native files even in its private extraction directory.
        AppContext.SetData(NativeDependencies.NativePathSetting, missing);
#else
        NativeDependencies.Configure(missing);
#endif

        ExpectMissing(() => H5F.is_accessible(path), missing);
        ExpectMissing(() => _ = H5T.NATIVE_INT, missing);
        ExpectMissing(() => H5.open(), missing);

#if BUNDLED_JIT
        AppContext.SetData(NativeDependencies.NativePathSetting, null);
#else
        var root = AppContext.BaseDirectory;
        var native = Path.Combine(root, "runtimes", NativeDependencies.RuntimeIdentifier, "native");
        NativeDependencies.Configure(Directory.Exists(native) ? native : root);
#endif

        try
        {
            long file = H5F.create(path, H5F.ACC_TRUNC);
            if (file < 0 || H5F.close(file) < 0 || H5F.is_accessible(path) <= 0 || H5T.NATIVE_INT <= 0 || H5.open() < 0)
            {
                throw new InvalidOperationException("The corrected configuration did not restore HDF5 access.");
            }
        }
        finally
        {
            File.Delete(path);
        }

        Console.WriteLine("PASS: typed calls, predefined identifiers and direct initialization recover after a failed load");
    }

    /// <summary>Require the original loader exception and the configured path, even on subsequent calls.</summary>
    private static void ExpectMissing(Action call, string missing)
    {
        try
        {
            call();
        }
        catch (DllNotFoundException error) when (error.Message.IndexOf(missing, StringComparison.Ordinal) >= 0)
        {
            return;
        }

        throw new InvalidOperationException("The missing library directory was accepted.");
    }
}
