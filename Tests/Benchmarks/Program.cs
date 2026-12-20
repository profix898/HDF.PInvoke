using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HDF.PInvoke;

namespace HdfBenchmarks;

/// <summary>Calibrates and measures verified HDF5 workloads in a single binding and runtime process.</summary>
internal static class Program
{
    /// <summary>Reads allocation counts when the running CLR provides the counter.</summary>
#if NETFRAMEWORK
    private static readonly Func<long> Allocated = (Func<long>)typeof(GC)
        .GetMethod("GetAllocatedBytesForCurrentThread", Type.EmptyTypes)?.CreateDelegate(typeof(Func<long>));
#else
    private static readonly Func<long> Allocated = GC.GetAllocatedBytesForCurrentThread;
#endif

    /// <summary>Validates an HDF5 status or identifier before the worker uses it.</summary>
    internal static long Check(long result)
    {
        if (result < 0) throw new InvalidOperationException("HDF5 returned " + result);

        return result;
    }

    /// <summary>Checks the active runtime and bindings, then records each verified batch to CSV.</summary>
    private static void Main(string[] args)
    {
        if (args.Length != 3) throw new ArgumentException("Expected a sample CSV path, sample count and target batch duration in milliseconds.");

        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int samples = int.Parse(args[1]);
        int milliseconds = int.Parse(args[2]);
        if (samples < 1 || milliseconds < 1) throw new ArgumentOutOfRangeException(nameof(args));

#if OLD_RELEASE
        NativeDependencies.ResolvePathToExternalDependencies();
#else
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "hdf5.dll")))
            NativeDependencies.Configure(AppContext.BaseDirectory);
#endif
        uint major = 0, minor = 0, patch = 0;
        Check(H5.get_libversion(ref major, ref minor, ref patch));
        var assembly = typeof(H5).Assembly;
        var framework = assembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName;
#if OLD_RELEASE
        bool expected = assembly.GetName().Version == new Version(1, 10, 11, 0) && major == 1 && minor == 14 && patch == 3;
#elif MODERN_BINDINGS
        bool expected = framework == ".NETCoreApp,Version=v8.0" && major == 2 && minor == 3 && patch == 0;
#else
        bool expected = framework == ".NETStandard,Version=v2.0" && major == 2 && minor == 3 && patch == 0;
#endif
        Console.WriteLine($"{assembly.FullName}; asset={framework}; native={major}.{minor}.{patch}; runtime={RuntimeInformation.FrameworkDescription}; arch={RuntimeInformation.ProcessArchitecture}");
        if (!expected || IntPtr.Size != 8) throw new InvalidOperationException("Unexpected wrapper, native version or process architecture.");
#if NET8_0
        const int expectedMajor = 8;
#elif NET11_0
        const int expectedMajor = 11;
#endif
#if NET8_0 || NET11_0
        if (Environment.Version.Major != expectedMajor)
            throw new InvalidOperationException("The benchmark host rolled forward to a different runtime major.");
#endif
#if !NETFRAMEWORK
        bool expectAot = Environment.GetEnvironmentVariable("HDF_BENCH_AOT") == "1";
        if (expectAot == System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
            throw new InvalidOperationException("Unexpected JIT/AOT execution mode.");
#endif
        using var output = new StreamWriter(args[0]);
        output.WriteLine("Workload,Sample,Iterations,NsPerOp,ManagedBytesPerOp");
        var path = Path.Combine(Path.GetTempPath(), "hdf-bench-" + Guid.NewGuid().ToString("N") + ".h5");
        try
        {
            using var suite = new Workloads(path, (name, prepare, operation, verify) =>
            {
                var focus = Environment.GetEnvironmentVariable("HDF_BENCH_INVESTIGATION");
                if (focus == "strings" && (name.StartsWith("utf8.fixed", StringComparison.Ordinal) ||
                    name.Contains(".direct.") || name.EndsWith(".direct", StringComparison.Ordinal))) return;
                if (focus == "1"
                    && !(name.StartsWith("metadata.", StringComparison.Ordinal) || name.StartsWith("utf8.variable128", StringComparison.Ordinal))) return;

                // Warm the actual call path and choose a batch large enough to amortize the clock.
                int count = 1;
                long ticks;
                do
                {
                    prepare();
                    ticks = Time(operation, count);
                    verify();
                    if (ticks >= Stopwatch.Frequency * milliseconds / 1000 || count >= 1 << 20) break;
                    count *= 2;
                } while (true);

                for (int i = 0; i < samples; i++)
                {
                    prepare();
                    long? before = Allocated?.Invoke();
                    ticks = Time(operation, count);
                    double? bytes = (Allocated?.Invoke() - before) / (double)count;
                    verify();
                    output.WriteLine($"{name},{i + 1},{count},{ticks * 1e9 / Stopwatch.Frequency / count:R},{bytes:R}");
                }
            });
            suite.Run();
        }
        finally
        {
            Check(H5.close());
            File.Delete(path);
        }
    }

    /// <summary>Measures only repeated workload calls using the monotonic timer.</summary>
    private static long Time(Action operation, int count)
    {
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) operation();

        return Stopwatch.GetTimestamp() - start;
    }
}
