using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: DisableRuntimeMarshalling]
[assembly: TypeForwardedTo(typeof(CLong))]
[assembly: TypeForwardedTo(typeof(CULong))]

namespace HDF.PInvoke
{
    /// <summary>
    /// Loads functions and exported globals from the same native HDF5 instance.
    /// </summary>
    public static class NativeDependencies
    {
        /// <summary>
        /// The AppContext key for an absolute directory containing private HDF5 native libraries.
        /// </summary>
        public const string NativePathSetting = "NativeDependenciesAbsolutePath";

        /// <summary>
        /// The environment variable for an absolute directory containing private HDF5 native libraries.
        /// </summary>
        public const string NativePathEnvironmentVariable = "HDF5_NATIVE_PATH";

        /// <summary>
        /// Serializes configuration, library selection, and first-load initialization.
        /// </summary>
        private static readonly object Sync = new object();

        /// <summary>
        /// Retains the validated core library handle for the lifetime of the binding.
        /// </summary>
        private static IntPtr core;

        /// <summary>
        /// Retains the high-level library handle associated with the selected core library.
        /// </summary>
        private static IntPtr highLevel;

        /// <summary>
        /// Stores the explicit directory selected before the first native load.
        /// </summary>
        private static string? configuredDirectory;

        /// <summary>
        /// Pins subsequent loads to the directory of the successfully loaded core library.
        /// </summary>
        private static string? loadedDirectory;

        /// <summary>
        /// Caches the packaged runtime identifier once it has been determined.
        /// </summary>
        private static string? runtimeIdentifier;

        // Registration must precede any P/Invoke, including types without a static constructor.
        // Do not load HDF5 here: callers can still configure a private native directory.
        /// <summary>
        /// Registers the assembly's native resolver before any managed API can invoke HDF5.
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2255", Justification = "Register the native resolver before any public P/Invoke can execute.")]
        [ModuleInitializer]
        internal static void InitializeResolver() =>
            NativeLibrary.SetDllImportResolver(typeof(NativeDependencies).Assembly, Resolve);

        /// <summary>
        /// Sets an absolute directory containing matching core and high-level libraries.
        /// Call before the first HDF5 operation. Missing or invalid files never fall back to another installation.
        /// </summary>
        /// <param name="directory">The absolute directory containing compatible core and high-level native libraries.</param>
        /// <exception cref="ArgumentNullException">The directory is null.</exception>
        /// <exception cref="ArgumentException">The directory is blank or is not an absolute path.</exception>
        /// <exception cref="InvalidOperationException">The core library has already been loaded.</exception>
        public static void Configure(string directory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(directory);

            if (!Path.IsPathFullyQualified(directory))
            {
                throw new ArgumentException("The native library directory must be absolute.", nameof(directory));
            }

            lock (Sync)
            {
                if (core != IntPtr.Zero)
                {
                    throw new InvalidOperationException("HDF5 is already loaded; its library directory cannot be changed.");
                }

                configuredDirectory = Path.GetFullPath(directory);
            }
        }

        /// <summary>
        /// The runtime identifier selected from the current process architecture.
        /// </summary>
        /// <value>The packaged runtime identifier for the current process.</value>
        public static string RuntimeIdentifier
        {
            get
            {
                var cached = runtimeIdentifier;

                if (cached != null)
                {
                    return cached;
                }

                var arch = RuntimeInformation.ProcessArchitecture;
                var os = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsLinux() ? "linux" :
                    OperatingSystem.IsMacOS() ? "osx" : throw new PlatformNotSupportedException("Unsupported HDF5 operating system.");

                if (os == "linux" && IsMusl())
                {
                    os = "linux-musl";
                }

                if ((arch != Architecture.X64 && arch != Architecture.Arm64) || (os == "osx" && arch != Architecture.Arm64))
                {
                    throw new PlatformNotSupportedException($"HDF5 does not support {os}/{arch} in this package.");
                }

                return runtimeIdentifier = os + "-" + arch.ToString().ToLowerInvariant();
            }
        }

        /// <summary>
        /// Detects musl without relying on the portable runtime identifier, which distribution-built runtimes replace with their own.
        /// </summary>
        private static bool IsMusl()
        {
            var rid = RuntimeInformation.RuntimeIdentifier;

            if (rid.Contains("-musl", StringComparison.Ordinal) || rid.StartsWith("alpine", StringComparison.Ordinal))
            {
                return true;
            }

            if (rid.StartsWith("linux-", StringComparison.Ordinal))
            {
                // Portable non-musl identifiers are produced only by glibc builds of the runtime.
                return false;
            }

            try
            {
                // Inspect the running process, not installed loaders: glibc hosts may also have musl installed.
                foreach (var mapping in File.ReadLines("/proc/self/maps"))
                {
                    if (mapping.Contains("ld-musl-", StringComparison.Ordinal) || mapping.Contains("libc.musl-", StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Without a readable process map the glibc assets remain the default.
            }

            return false;
        }

        /// <summary>
        /// Routes known HDF5 imports to retained handles and leaves unrelated imports to the runtime.
        /// </summary>
        private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath) => name switch
        {
            Constants.DLLFileName or "hdf5.dll" => GetLibraryHandle(false),
            Constants.HLDLLFileName or "hdf5_hl.dll" => GetLibraryHandle(true),
            _ => IntPtr.Zero
        };

        /// <summary>
        /// Loads HDF5 without initialization when necessary and requests suppression of its exit handler.
        /// </summary>
        internal static int DisableAutomaticShutdown()
        {
            lock (Sync)
            {
                if (core != IntPtr.Zero)
                {
                    return -1;
                }

                LoadLibraryHandle(false, true, out var status);
                if (status >= 0)
                {
                    // Publish both opt-outs before another caller can register a persistent callback.
                    CallbackRoots.DisableAutomaticShutdown();
                }

                return status;
            }
        }

        /// <summary>
        /// Gets the retained core or high-level handle, loading and validating it on first use.
        /// </summary>
        internal static IntPtr GetLibraryHandle(bool high) => LoadLibraryHandle(high, false, out _);

        /// <summary>
        /// Selects and validates a coherent native library pair under the configuration lock.
        /// </summary>
        private static IntPtr LoadLibraryHandle(bool high, bool disableAutomaticShutdown, out int shutdownStatus)
        {
            shutdownStatus = -1;

            lock (Sync)
            {
                if (core == IntPtr.Zero)
                {
                    var directory = configuredDirectory ?? AppContext.GetData(NativePathSetting) as string ??
                                                                Environment.GetEnvironmentVariable(NativePathEnvironmentVariable);
                    IntPtr candidate;

                    if (!string.IsNullOrEmpty(directory))
                    {
                        if (!Path.IsPathFullyQualified(directory))
                        {
                            throw new ArgumentException($"{NativePathSetting}/{NativePathEnvironmentVariable} must be an absolute directory.");
                        }

                        loadedDirectory = Path.GetFullPath(directory);
                        candidate = LoadFromDirectory(loadedDirectory, false);
                    }
                    else
                    {
                        // Only the packaged search needs a RID. Private deployments must match the process ABI.
                        var rid = RuntimeIdentifier;
                        candidate = IntPtr.Zero;

                        foreach (var probe in ProbeDirectories(rid))
                        {
                            if (!File.Exists(Path.Combine(probe, FileName(false))))
                            {
                                continue;
                            }

                            // A broken app-local library is an error, not a reason to load a system copy.
                            loadedDirectory = probe;
                            candidate = LoadFromDirectory(probe, false);
                            break;
                        }

                        if (candidate == IntPtr.Zero)
                        {
                            loadedDirectory = null;

                            try
                            {
                                // Honors the assembly's load context and .deps.json native asset probing.
                                // This overload does not recurse into SetDllImportResolver.
                                candidate = NativeLibrary.Load(Constants.DLLFileName, typeof(NativeDependencies).Assembly,
                                    DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory);
                            }
                            catch (DllNotFoundException e)
                            {
                                throw new DllNotFoundException($"Cannot load HDF5 for {rid}. Deploy the matching runtimes/{rid}/native assets, " +
                                                                                                    $"or call NativeDependencies.Configure with their absolute directory. Probed: {string.Join(", ", ProbeDirectories(rid))}", e);
                            }
                        }
                    }

                    try
                    {
                        // This opt-out must precede even the version query, which initializes HDF5.
                        if (disableAutomaticShutdown)
                        {
                            unsafe
                            {
                                var disableAtExit = (delegate* unmanaged[Cdecl]<int>)NativeLibrary.GetExport(candidate, "H5dont_atexit");
                                shutdownStatus = disableAtExit();
                            }
                        }

                        ValidateVersion(candidate);
                    }
                    catch
                    {
                        NativeLibrary.Free(candidate);
                        loadedDirectory = null;
                        throw;
                    }

                    // Retain handles for process lifetime: cached P/Invoke stubs and global IDs must remain valid.
                    core = candidate;
                }

                if (!high)
                {
                    return core;
                }

                if (highLevel == IntPtr.Zero)
                {
                    if (OperatingSystem.IsWindows()) WindowsLibraryConflict.CheckCore(core);

                    highLevel = loadedDirectory != null ? LoadFromDirectory(loadedDirectory, true) :
                                                                NativeLibrary.Load(Constants.HLDLLFileName, typeof(NativeDependencies).Assembly,
                                                                    DllImportSearchPath.SafeDirectories | DllImportSearchPath.AssemblyDirectory);
                }

                return highLevel;
            }
        }

        /// <summary>
        /// Enumerates explicit and packaged native directories in deterministic precedence order.
        /// </summary>
        [UnconditionalSuppressMessage("SingleFile", "IL3000:Avoid accessing Assembly file path when publishing as a single file",
            Justification = "Empty Location in single-file and NativeAOT deployments falls back to AppContext.BaseDirectory and NativeLibrary.Load.")]
        private static IEnumerable<string> ProbeDirectories(string rid)
        {
            var assemblyDirectory = Path.GetDirectoryName(typeof(NativeDependencies).Assembly.Location);
            var seen = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

            foreach (var root in new[] { assemblyDirectory, AppContext.BaseDirectory })
            {
                if (string.IsNullOrEmpty(root))
                {
                    continue;
                }

                foreach (var path in new[] { Path.Combine(root, "runtimes", rid, "native"), root })
                {
                    if (seen.Add(path))
                    {
                        yield return path;
                    }
                }
            }
        }

        /// <summary>
        /// Returns the exported address for an optional core function, throwing when the native build omits it.
        /// </summary>
        internal static IntPtr GetOptionalExport(string symbol, ref IntPtr cache)
        {
            var address = System.Threading.Volatile.Read(ref cache);
            if (address != IntPtr.Zero) return address;

            if (!NativeLibrary.TryGetExport(GetLibraryHandle(false), symbol, out address))
            {
                throw new PlatformNotSupportedException($"The loaded HDF5 build does not support {symbol} on {DescribeProcess()}.");
            }

            System.Threading.Volatile.Write(ref cache, address);

            return address;
        }

        /// <summary>
        /// Describes the process for error messages without requiring a packaged runtime identifier.
        /// </summary>
        private static string DescribeProcess() => RuntimeInformation.OSDescription + " " + RuntimeInformation.ProcessArchitecture;

        /// <summary>
        /// Selects the platform filename for the core or high-level native library.
        /// </summary>
        private static string FileName(bool high)
        {
            var name = high ? "hdf5_hl" : "hdf5";

            return OperatingSystem.IsWindows() ? name + ".dll" : "lib" + name + (OperatingSystem.IsMacOS() ? ".dylib" : ".so");
        }

        /// <summary>
        /// Loads a nonempty native file and adds architecture and dependency context to loader errors.
        /// </summary>
        private static IntPtr LoadFromDirectory(string directory, bool high)
        {
            var file = Path.Combine(directory, FileName(high));

            if (!File.Exists(file) || new FileInfo(file).Length == 0)
            {
                throw new DllNotFoundException($"Missing or empty HDF5 native library: {file}. Deploy real library files, not empty symlink placeholders.");
            }

            try
            {
                return NativeLibrary.Load(file);
            }
            catch (Exception e) when (e is DllNotFoundException || e is BadImageFormatException)
            {
                throw new DllNotFoundException($"Cannot load {file} for {DescribeProcess()}. Check binary architecture and its native dependencies. {e.Message}", e);
            }
        }

        /// <summary>
        /// Rejects native libraries outside the supported HDF5 2.3 ABI series.
        /// </summary>
        private static unsafe void ValidateVersion(IntPtr handle)
        {
            var getVersion = (delegate* unmanaged[Cdecl]<uint*, uint*, uint*, int>)NativeLibrary.GetExport(handle, "H5get_libversion");
            uint major = 0, minor = 0, release = 0;

            if (getVersion(&major, &minor, &release) < 0 || major != 2 || minor != 3)
            {
                throw new NotSupportedException($"This binding requires HDF5 2.3.x; the loaded native library reports {major}.{minor}.{release}.");
            }
        }
    }
}
