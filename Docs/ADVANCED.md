# HDF.PInvoke: integration and contributor guide

This guide covers the modern `net8.0` implementation, native builds and package contributions. Start with [README.md](../README.md) for installation and API examples. See [LEGACY.md](LEGACY.md) for .NET Standard and .NET Framework integration.

For reproducible performance comparisons across package versions, managed targets and NativeAOT, see the [benchmark guide](BENCHMARKS.md).

## Repository layout

| Path | Purpose |
| --- | --- |
| `Sources/HDF.PInvoke` | Signed net8.0 and netstandard2.0 bindings and NuGet package |
| [`AddOns`](../AddOns/README.md) | Optional compression filters and a separate ROS3 project excluded from the build |
| `Tests/HDF.PInvoke.Tests` | Integration tests against real native HDF5 |
| `Tests/HDF.PInvoke.Smoke` | Managed export, ABI, loading and plugin-context checks |
| `Native/hdf5` | Unmodified official source submodule |
| `Native/HDF5Options.cmake` | Native configuration and source-pin verification |
| `Native/Tests` | Header-derived ABI probe and incompatible-version fixture |
| `Tools/BindingGenerator` | Compiler-hosted incremental generation of legacy bindings |
| `Tests/BindingGenerator.Tests` | Source transformations, diagnostics and incremental-generation regressions |
| `Build/HDF5.props` | Pinned HDF5, zlib and libaec versions/revisions |
| `Build/Native` | Ignored native build, install and runtime outputs |
| `Build/Artifacts` | Ignored test results, packages and consumer deployments |

The root `Build` directory contains versioned build scripts and configuration. Script names use lower camel case and begin with the operation, such as `buildNative.ps1`, `testPack.ps1`, or `writeApiCoverage.ps1`. Its `Artifacts` and `Native` subdirectories contain generated output and are ignored by Git; they are distinct from the versioned top-level `Native` source directory.

## Managed and native loading

NuGet supplies the managed assembly and platform libraries under `runtimes/<rid>/native`. .NET resolves the managed assembly through its normal dependency/load-context mechanisms. A module initializer registers its native import resolver without eagerly opening HDF5. Call `H5.dont_atexit()` before any other HDF5 operation to opt out of automatic shutdown; the loader invokes the native opt-out before its version query initializes HDF5. The opt-out succeeds only once, and subsequent/late calls return a negative status. Call `H5.close()` explicitly when finished if automatic shutdown was disabled.

Functions imported from logical names `hdf5` and `hdf5_hl`, and exported globals such as `H5P.FILE_ACCESS`, share cached native handles. Global properties cache symbol addresses and read the current identifier on each access. They follow HDF5’s initialization and termination flags, so a first access after `H5.close()` reopens HDF5 when needed. This prevents a successful function call from being followed by a failed global lookup against a fixed Linux path.

Configuration precedence, before first native use:

1. `NativeDependencies.Configure(absoluteDirectory)`.
2. `AppContext.SetData(NativeDependencies.NativePathSetting, absoluteDirectory)`.
3. The `HDF5_NATIVE_PATH` environment variable.

These overrides select a directory, not a filename. Relative paths and reconfiguration after loading are rejected. The old app.config setting and System.Configuration dependency are removed.

Without an override, the resolver checks:

1. The binding assembly's `runtimes/<process-rid>/native` directory, then its own directory.
2. The application base directory's corresponding runtime directory, then the base directory itself.
3. .NET's assembly-aware native probing, including dependency metadata and the assembly load context.

The process architecture selects the runtime, so an emulated x64 process needs x64 assets even on an ARM64 host. A selected file that is invalid or has missing dependencies fails with contextual diagnostics; an explicit location never silently falls back. When a directory supplies the core library, it must also supply the high-level library.

Before binding globals, the loader checks that the native library reports HDF5 2.3.x. Accepted handles remain loaded for process lifetime. Unloading a managed plugin context does not unload HDF5 beneath cached function pointers. Loading does not modify PATH or the working directory and does not create symlinks or write application files.

## Native assets and platform constraints

The package supplies shared core and high-level libraries with statically linked zlib and libaec. Both Deflate and SZIP support encoding and decoding without a separate plugin. Canonical names are `hdf5.dll` / `hdf5_hl.dll`, `libhdf5.so` / `libhdf5_hl.so`, and `libhdf5.dylib` / `libhdf5_hl.dylib`. Unix and macOS builds set `CMAKE_PLATFORM_NO_VERSIONED_SONAME=ON` so each platform emits a single unversioned shared library per target without duplicate versioned symlink copies or dual-SONAME loading.

Linux glibc artifacts are built with GCC inside the prebuilt PyPA manylinux_2_28 images and load on glibc 2.28 or later; `buildNative.ps1` records the newest glibc symbol version the libraries import and rejects anything above that baseline, and packing rejects runtimes without such a record. Alpine 3.24 builds provide `linux-musl-x64` and `linux-musl-arm64`; neither Linux variant is an Android build. macOS ARM64 uses deployment target 13.0; Windows needs the Microsoft Visual C++ v14 Redistributable for the process architecture, at least as recent as the MSVC toolset used for the native build. Visual Studio 2026 builds use the dynamic C runtime (`/MD`); the redistributable is installed separately. See the [version table and runtime downloads](../README.md#versioning-and-file-compatibility). Native dependencies must match the process architecture. Mobile targets are outside the supported matrix.

The build intentionally disables MPI, ROS3, HDFS and the C++/Fortran/Java bindings. Thread safety is disabled because upstream does not support the high-level/thread-safe combination without an unsupported-build override. Applications must serialize calls across all users of the library in a process. Internal thread support is enabled for the HDF5 2.3 worker pool. A private native build needs that option to use the thread-control APIs. Calling one of those APIs when its native export is absent throws `PlatformNotSupportedException`. To advertise a filter’s capabilities, select `H5Z.CLASS_T_VERS_3` and set `feature_flags` only for guarantees the callback actually provides. Older filter class versions use zero flags.

### External filter plugins

Install [HDF.PInvoke.Filters](../AddOns/HDF.PInvoke.Filters/README.md) for Zstandard and LZF. Use `H5Filters.RegisterAll()` to register both. To load only Zstandard, call `Zstandard.Register()` before reading or `Zstandard.SetFilter(dcpl)` to register and configure compression for writes. The add-on resolves the plugin from the package’s native assets and retains the module across HDF5 shutdown. Register it again before reading after a shutdown.

Deflate and SZIP work out of the box. Beyond the core and the two add-on filters, install the appropriate plugins separately. The IDs in `H5Z.filter_t` include [registered HDF5 plugin IDs](https://github.com/HDFGroup/hdf5_plugins/blob/master/docs/RegisteredFilterPlugins.md) for Zstandard, LZ4, LZF, Blosc, Blosc2, Bitshuffle, ZFP and SZ. An ID identifies the on-disk filter. For example, a Blosc2 pipeline that uses Zstd internally still requires the Blosc2 plugin.

HDF5 can discover native plugins in a trusted directory added with `H5PL.prepend(absoluteDirectory)` or configured through `HDF5_PLUGIN_PATH`. Only use directories whose contents you control. HDF5 loads executable code from them. Call `H5Z.filter_avail` to check availability and `H5Z.get_filter_info` to check the encoder and decoder separately. A reader needs the same filters used for each stored chunk.

For example, after configuring discovery, enable Zstandard level 3 on a chunked dataset creation property list.

```csharp
const H5Z.filter_t zstd = H5Z.filter_t.ZSTD;
uint capabilities = 0;
if (H5Z.filter_avail(zstd) <= 0 ||
    H5Z.get_filter_info(zstd, ref capabilities) < 0 ||
    (capabilities & H5Z.CONFIG_ENCODE_ENABLED) == 0)
{
    throw new InvalidOperationException("A Zstandard encoder is required.");
}

if (H5P.set_filter(dcpl, zstd, H5Z.FLAG_MANDATORY, (IntPtr)1, new uint[] { 3 }) < 0)
{
    throw new InvalidOperationException("Cannot configure Zstandard compression.");
}
```

For explicit registration, load HDF5 first and then load the trusted plugin by absolute path. Its architecture, HDF5 ABI and native dependencies must match the selected core. On musl, an absolute path used by the wrapper may not satisfy the plugin’s dependency on `libhdf5.so` by name. Deploy the plugin alongside the same core with a relative `$ORIGIN` runpath. Verify that `H5PLget_plugin_type()` returns `H5PL.type_t.TYPE_FILTER` (value zero) and that the versioned descriptor returned by `H5PLget_plugin_info()` has the expected filter ID. Pass that descriptor to `H5Z.register(IntPtr)`.

Registration is global to the loaded HDF5 instance. A successful registration replaces an existing filter with the same ID. HDF5 copies the descriptor and borrows its name and function pointers. Keep the module loaded until all affected datasets are closed and `H5Z.unregister` succeeds, or until `H5.close()` succeeds. If unregistration fails, keep the module loaded. Register again after reopening the library. For managed callbacks use `H5Z.register(ref H5Z.class_t)` so the wrapper retains the delegates.

### Using a private ROS3 build

The read-only S3 driver is compiled into HDF5. To use it, build the core and high-level libraries together with the AWS dependencies and pass `-DHDF5_ENABLE_ROS3_VFD=ON` after the initial CMake cache argument. Call `NativeDependencies.Configure(absoluteDirectory)` before any other HDF5 call, including `H5FD.is_ros3_available()`. The probe loads the selected core and checks for the driver without contacting S3. All property lists and file handles must belong to this same HDF5 instance.

On either managed target, initialize `H5FD.ros3_fapl_t` with `version = H5FD.CURR_ROS3_FAPL_T_VERSION` and leave `authenticate` at zero for anonymous reads. Pass the structure by reference to `H5P.set_fapl_ros3` on a fresh `H5P.FILE_ACCESS` list. Set any endpoint, session token or block cache options on that list before passing it to `H5F.open` with `H5F.ACC_RDONLY`. Check every return value and close the file and property list. Missing driver exports throw `PlatformNotSupportedException`.

Treat the configuration, property list copies and token buffers as credentials. The getters return null-terminated UTF-8 bytes and can truncate to the supplied buffer. Allocate `H5FD.ROS3_MAX_SECRET_TOK_LEN + 1` bytes for a token. The wrapper returns a negative status for an unset token and rejects replacing an existing token. Use a fresh list when rotating credentials. To run the offline property-list tests against a private build, set `HDF5_NATIVE_PATH` to its absolute library directory and `HDF5_TEST_ROS3=1`, then run `dotnet test Tests/HDF.PInvoke.Tests --filter FullyQualifiedName~Ros3Tests`.

## ABI and marshalling rules

`hid_t` is 64-bit; native booleans use one byte. C `long` and `unsigned long` use `System.Runtime.InteropServices.CLong` and `CULong` where their width differs between Windows and Unix; `lib/net8.0` forwards both types to the BCL so `.NET Standard 2.0` libraries unify cleanly on modern runtimes. Never substitute a C# `long` merely because a C declaration says `long`.

Strings are UTF-8. The `net8.0` assembly enables `[assembly: DisableRuntimeMarshalling]`. Shared forward declarations use `[LibraryImport(..., StringMarshalling = StringMarshalling.Utf8)]` with `[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]`, avoiding per-call heap allocations for typical UTF-8 names, while `Interop/Modern/*.Span.cs` exposes zero-copy `Span<T>` / `ReadOnlySpan<T>` overloads and truncation-free UTF-8 `string` getters (`stackalloc` fast path with pooled retry) on `.NET 8+`. Managed `StringBuilder` output overloads rent zero-cleared pooled byte buffers and decode directly into the builder without intermediate string allocations. Native lengths remain byte counts, and raw byte-array overloads require correctly sized, NUL-terminated buffers. Synchronous iteration, scatter and error-walk callbacks (`CallbackBridge`, `ErrorWalk`, `H5D.iterate`) use `[UnmanagedCallersOnly]` bridges on `.NET 8+` with exception capture/rethrow; stored and asynchronous `[UnmanagedFunctionPointer]` callbacks use blittable scalar/`IntPtr` signatures and must remain rooted while native code can invoke them. User-defined link (`H5L.register`) and filter (`H5Z.register`) registrations copy their UTF-8 descriptions/names into owned memory and retain their callbacks until successful replacement, unregistration or explicit library shutdown (`H5.close()`). `H5.atclose` rejects callbacks from collectible `AssemblyLoadContext`s because native HDF5 cannot unregister close hooks before context unload. Property-list callbacks, error-stack handlers and datatype conversion callbacks stay rooted until a successful `H5.close()`. Event sets retain their current callbacks through replacement or final closure. Stored managed callbacks must belong to a non-collectible assembly load context. Error stacks can copy a handler and event sets can have multiple native references. Keep caller-owned callback state valid for as long as HDF5 may access it. Optional driver functions are resolved only when requested and report unsupported features explicitly.

For deterministic shutdown, call `H5.close()` after the final user of the library finishes. Successful persistent callback registration also installs a managed process-exit handler so native HDF5 can invoke those callbacks while the CLR is still running. A successful early `H5.dont_atexit()` leaves shutdown under application control. Abrupt process termination bypasses normal shutdown handlers.

The UTF-8 string helpers use an HDF5 variable-length string memory datatype. For a fixed-length string dataset or attribute, use the regular read/write API with its fixed-length datatype and respect its character set and padding. For name-length and rank queries use `H5A.get_name(id, IntPtr.Zero, (byte[]?)null)` and `H5S.get_simple_extent_ndims(id)`.

The packaged core exports `HDFPinvoke_push_message` from [ErrorMessage.c](../Native/ErrorMessage.c). The platform C compiler calls variadic `H5Epush2` with a constant `"%s"` format, so .NET and NativeAOT pass only fixed arguments and percent signs remain literal. Private HDF5 builds must include this source in their shared core for `H5E.push`. A stock library without the adapter raises `EntryPointNotFoundException` when this method is called.

Span overloads validate supplied coordinate counts and buffer byte capacity before calling native APIs that cannot see the span length. Typed buffers are checked against the HDF5 memory datatype size, rather than assuming `sizeof(T)` matches it. Dataset memory selections require storage through their row-major bounding endpoint, including selection offsets; a sparse selection's point count alone is not a sufficient capacity. These checks add metadata queries but do not copy element buffers or allocate managed storage on the successful core I/O path. Callers who already validate their buffers and need the lowest overhead can use the existing pointer overloads. Typed iteration requires an exact match between `sizeof(T)` and the native element size because its callback exposes each element as `ref T`.

For dataset reads and writes, use `H5S.BLOCK` as the memory space to pack an explicit file selection contiguously. Use `H5S.PLIST` as the file space to apply a transfer property list selection. HDF5 has no public getter for that selection. With `H5S.PLIST` and either `H5S.ALL` or `H5S.BLOCK` memory, span overloads conservatively require capacity for the entire dataset. Supply an explicit memory dataspace to use a smaller buffer.

### Creating a scalar UTF-8 attribute

`H5T.create_variable_utf8_string()` returns a new, caller-owned copy of `H5T.C_S1` configured with `H5T.VARIABLE` and `H5T.cset_t.UTF8`. A negative identifier signals failure. Reuse the datatype for multiple creations if needed, then close it once. The stored datatype remains part of each object.

This example adds a description to an existing writable dataset. It leaves the dataset open.

```csharp
long type = -1, space = -1, attribute = -1;
try
{
    type = H5T.create_variable_utf8_string();
    space = H5S.create(H5S.class_t.SCALAR);
    if (type < 0 || space < 0)
        throw new InvalidOperationException("Cannot create the string type or scalar dataspace.");

    attribute = H5A.create(dataset, "description", type, space);
    if (attribute < 0 || H5A.write_utf8_string(attribute, "Temperatur in °C") < 0)
        throw new InvalidOperationException("Cannot create or write the description.");

    if (H5A.read_utf8_string(attribute, out var description) < 0)
        throw new InvalidOperationException("Cannot read the description.");

    Console.WriteLine(description ?? "(null)");
}
finally
{
    if (attribute >= 0) H5A.close(attribute);
    if (space >= 0) H5S.close(space);
    if (type >= 0) H5T.close(type);
}
```

Use the same type and space with `H5D.create` for a scalar dataset, then call `H5D.write_utf8_string` and `H5D.read_utf8_string`. Both classes require a scalar dataspace for these calls. A vector of length one, an empty array or a null dataspace raises `ArgumentException`. Check the status even if the returned string is null. A successful read can return a stored null, while a negative status indicates native failure. The returned string is managed and requires no native cleanup.

### String arrays

Both targets provide `read_utf8_strings` and `write_utf8_strings` on `H5D` and `H5A` for synchronous transfers of entire variable-length UTF-8 datasets and attributes. Entries follow row-major order. A scalar takes one entry, and a null dataspace takes none. Null and empty strings are distinct. Embedded NUL and invalid UTF-16 input are rejected. Dataset reads use a private transfer property list to track native string allocations independently of the output buffer. A failed read can release earlier allocations without inspecting partially written pointers. Attribute reads use the default HDF5 allocator and reclaim the successfully read buffer after decoding, including when decoding throws. Before writing an attribute, the UTF-8 helpers check the file's access mode. They return a negative status for a read-only file and preserve the value cached by the open attribute handle.

### UTF-8 spans and borrowed bytes on .NET 8+

`H5D` and `H5A` provide the same synchronous overloads. For a scalar, pass a `ReadOnlySpan<byte>` without a terminator. The wrapper validates UTF-8, rejects embedded NUL bytes and terminates a private copy without converting through UTF-16. An empty span stores an empty string. Use `value: null` to store a null string. This named argument also disambiguates a bare `null` on C# 12 and earlier compilers.

```csharp
if (H5A.write_utf8_string(attribute, "Temperatur in °C"u8) < 0)
    throw new InvalidOperationException("Cannot write the description.");
```

For a dataset containing three strings, the following calls use slices of existing arrays. Both spans must match the full element count. A slice selects part of the managed buffer, while the transfer covers the entire dataset. Decoding still creates individual strings. A decoding error can leave earlier destination slots populated.

```csharp
string?[] source = ["skip", "東京", "", null, "skip"];
string?[] destination = new string?[5];
if (H5D.write_utf8_strings(dataset, source.AsSpan(1, 3)) < 0 ||
    H5D.read_utf8_strings(dataset, destination.AsSpan(1, 3)) < 0)
    throw new InvalidOperationException("Cannot transfer the labels.");
```

Use a `Utf8StringVisitor` to process validated bytes directly, for example to count matches without decoding managed strings.

```csharp
long matches = 0;
int status = H5D.read_utf8_strings(dataset, (index, utf8, isNull) =>
{
    if (!isNull && utf8.SequenceEqual("東京"u8))
        matches++;
});

if (status < 0)
    throw new InvalidOperationException("Cannot read the labels.");
```

The visitor receives a zero-based row-major index and a borrowed span without the terminator. Null and empty strings both have zero bytes. Check `isNull` to distinguish them. Copy any bytes you need to retain before returning. Keep HDF5 open until the read returns so the wrapper can reclaim native memory. The native read completes before iteration begins, so memory usage still scales with the whole object. A visitor exception or invalid UTF-8 stops iteration and propagates after cleanup. Earlier callbacks may already have run.

### Native UTF-8 pointer tables

If your application already owns a contiguous table of pointers to NUL-terminated UTF-8 strings, pass the table directly to the typed write API. Each pointer must remain valid and stable throughout the synchronous call. A zero pointer represents null. An empty string needs a pointer to a zero byte. The wrapper checks buffer capacity but cannot validate the pointed-to memory, its encoding or its lifetime.

```csharp
static int WriteLabels(long dataset, ReadOnlySpan<nint> pointers)
{
    long type = H5T.create_variable_utf8_string();
    if (type < 0)
        return -1;

    try
    {
        return H5D.write<nint>(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, pointers);
    }
    finally
    {
        H5T.close(type);
    }
}
```

In unsafe code, construct the span with `new ReadOnlySpan<nint>((void*)tableAddress, count)`. For attributes use `H5A.write<nint>(attribute, type, pointers)`. On .NET Standard 2.0 the raw `IntPtr` overloads accept the address of the table and require caller-side capacity checks. Writes leave ownership with the caller. For reads, prefer the visitor so the wrapper handles reclamation of native strings.

### Raw chunks and encoded buffers

For raw chunks, use the span overload of `H5D.read_chunk2` to query the required size with an empty span. The native call reports the required size even when it skips a read because the buffer is too small. The span overload of `H5D.read_chunk` throws in that case because it has no size output. Palette reads require a valid attached palette index and a rank-two dataset. They read one unsigned byte per element. The pointer overload requires caller-owned storage for the entire palette.

The wrapper cannot validate pointers embedded in unmanaged records, variable-length payload ownership, or the contents of encoded buffers. `H5S.decode` and `H5P.decode` have no native input-length parameter: pass only complete, trusted serialized data. A span pins storage only for the synchronous call; it does not make retained native pointers safe or permit concurrent access to the serial HDF5 build. UTF-8 string getters retry if the native value grows and reject lengths that exceed managed capacity instead of silently truncating.

The ABI probe compares sizes and field offsets from the pinned native headers with managed layouts. The export audit verifies required entry points exist; it does not by itself prove each signature is correct. Integration tests exercise actual calls, buffers, callbacks and data roundtrips.

## Build prerequisites

Install the .NET SDK selected by `global.json`, PowerShell 7.4 or later, Git, CMake and a native C compiler. The native project requires CMake 3.26 or later; the Visual Studio 2026 generator requires CMake 4.2 or later. Host Unix builds default to Ninja. The manylinux release build uses GNU Make. Run each build on the target architecture with native-architecture PowerShell.

```sh
git submodule update --init --recursive
pwsh -File Build/buildNative.ps1
pwsh -File Build/testManaged.ps1
```

For Windows with Visual Studio 2026:

```powershell
./Build/buildNative.ps1 -Rid win-x64 -Generator 'Visual Studio 18 2026' -Jobs 4
./Build/testManaged.ps1 -Rid win-x64
```

Windows ARM64 CI selects the installed stable MSVC 14.44 toolset through Visual Studio 2026 (`-Toolset 'v143,version=14.44'`). MSVC 14.51 has a confirmed [ARM64 compiler crash while building HDF5 2.2](https://github.com/actions/runner-images/issues/15052). This toolset selection preserves upstream sources, Release optimization and the full native test suite; the resulting libraries and tests run natively on ARM64. Use a fresh `-BuildDirectory` when changing CMake generators or toolsets.

For a release-compatible Linux build, run `bash Build/buildManylinux.sh` from an x64 or ARM64 Linux host with Docker and native PowerShell available. The script uses the x64 image digest from the [HDF5 2.3.0 release workflow](https://github.com/HDFGroup/hdf5/blob/2.3.0/.github/workflows/ctest.yml#L1050-L1151) and the corresponding ARM64 image from the same PyPA release. PowerShell runs on the host. CMake builds HDF5 and the ABI probe inside the image, and CTest runs both test suites there. The checkout is mounted at the same absolute path so the host can stage and hash the tested libraries. Run `Build/testManaged.ps1` and `Build/testLegacy.ps1 -Rid <rid>` on the host to exercise the staged libraries outside the container.

For Linux under WSL, install the prerequisites inside the distribution and run the Linux scripts there. Prefer a checkout on WSL's Linux filesystem for the native I/O tests; a checkout on `/mnt/c` or `/mnt/e` can be substantially slower. A Windows native build does not validate Linux libraries. When sharing a Windows checkout with WSL, the high-level image test rejects CRLF palette files. The build script normalizes line endings in the generated `earth.pal` and `sepia.pal` test copies on Unix; upstream sources remain unchanged.

When keeping the checkout on a Windows drive, place the native build and upstream test files on the Linux filesystem:

```sh
pwsh -File Build/buildNative.ps1 -Rid linux-x64 -BuildDirectory /tmp/hdf5-pinvoke-native-linux-x64
```

`-BuildDirectory` must be absolute. Installed/staged assets and JUnit summaries still go under the checkout; detailed upstream CTest logs stay in the selected build directory.

## Validation and CI

Native builds default to upstream full mode (level 1), which runs the registered suite with reduced stress repetition counts. Use `-TestExpressLevel 0` for exhaustive stress iterations. Packaging accepts levels 0 and 1, not quick/smoke levels 2 and 3. No individual test exclusions are added.

`buildNative.ps1` configures and builds the pinned upstream source, runs its CTest suite, installs/stages the native assets, and builds/runs the ABI probe. It invalidates the previous build manifest before starting. Only a successful run writes the new manifest with source revisions, feature settings, hashes and the upstream test result.

The upstream suite uses full-suite mode with reduced stress repetition (`HDF_TEST_EXPRESS=1`) for enabled components, including C/API, SWMR and high-level tests. Tests for components not built are excluded. CTest entries may include fixtures and internal feature skips; the entry count is not a count of individual assertions. Managed package consumers separately validate compressed core/high-level data round-trips.

`testManaged.ps1` performs a locked restore, Release build, integration tests and separate-process loading checks. These cover automatic and explicit loading, globals-first initialization, a private AssemblyLoadContext, unrelated working directories, invalid/empty libraries, incompatible native versions and rejected configuration changes. The ABI contract is in `Build/Native/interop/<rid>/abi-layout.txt`.

CI runs native checks and both managed implementations on Windows/Linux x64 and ARM64 and macOS ARM64. Native Linux jobs cover glibc and musl. Branch and PR builds verify the HDF5 checkout against its pin before reusing a matching native build. Version tags rebuild and test all seven native runtimes from source. Package consumers exercise the modern assembly on .NET 8 and .NET 10 (both JIT and `PublishAot=true` NativeAOT, including transitive `.NET Standard 2.0` type-forwarding), roll the .NET 10 consumer forward to the newest installed runtime, and cover the .NET Standard assembly; trimmed single-file consumers verify both side-by-side native libraries and extraction. Windows x64 tests `net461`, `net462` and `net472` consumers, and Windows ARM64 tests `net472`. These checks run on the installed .NET Framework 4.8 family runtime and exercise direct and transitive references, with and without a runtime identifier. The Filters consumer verifies that both packages deploy their native libraries without a runtime identifier. Linux x64 also runs a transitive net472 package consumer on standalone Mono. CI collects the runtimes into a candidate package and runs clean consumers on every target. After validation, download the package and symbols from the `nuget-packages` artifact in GitHub Actions. Failed native tests prevent staging and downstream packaging. Logs are uploaded even on failure; upstream JUnit results are in `Build/Artifacts/tests/<rid>/native-upstream.xml`, and detailed CTest logs are under the native build's `Testing/Temporary` directory.

The integration suite exercises actual native calls, Unicode data, callbacks and ABI regressions. Allocator tests use HDF5 allocation, resizing and freeing as a matched family. Library capability tests verify that the supplied native build requires serialized calls. The ABI probe checks structure layouts; the export audit checks every required import. The `net8.0` target enables `[assembly: DisableRuntimeMarshalling]`, `<IsAotCompatible>true</IsAotCompatible>` (covering trimming, single-file and NativeAOT analyzers) and `<EnablePackageValidation>true</EnablePackageValidation>`; NativeAOT (`PublishAot=true`) is validated in clean package consumers on all seven runtime identifiers.

### Process-wide state and stress tests

The modern and legacy test scripts launch separate processes for HDF5 shutdown registration, free-list limits, datatype locking and converter registration. These settings can outlive individual files or cannot be undone. SZIP tests verify compression and persisted reads with entropy coding and nearest-neighbor coding. They also check that invalid block sizes leave existing filters usable.

Set `HDF5_STRESS=1` before running `./Build/testManaged.ps1` and `./Build/testLegacy.ps1` with the appropriate `-Rid`. For Alpine, use `HDF5_STRESS=1 bash Build/Alpine/runAlpine.sh build`. In GitHub Actions, enable the **stress** option when starting the build manually.

The stress tests repeat file and dataset operations under garbage collection, count allocations and frees through a custom variable-length memory manager, and access a sparse dataset beyond 32 GiB. A separate single-writer, multiple-reader (SWMR) test starts a reader process after the writer enters SWMR mode. The reader refreshes its view and verifies each flushed batch before acknowledging it. Calls remain serialized within each process. On Windows only, the test disables file locking on the private reader's access property list because its shared byte-range lock would block the writer's flushes. This leaves library defaults unchanged.

### Managed coverage and file interchange

After running `testManaged.ps1` and `testLegacy.ps1`, run `./Build/testCoverage.ps1 -Rid win-x64` or `./Build/testCoverage.ps1 -Rid linux-x64`. Both runs reuse the Release test assemblies and the Microsoft coverage collector from the locked test dependencies. Open the per-binding `index.html` files under `Build/Artifacts/coverage/<rid>/<run>/` for class-level results. The corresponding Cobertura XML files contain individual line hits. GitHub Actions displays wrapper line and branch rates in the job summary and publishes the reports as `managed-coverage-<rid>`.

The rates cover managed execution within the integration test process. Compare each binding with its own baseline because each uses different generated code. Native HDF5, loader subprocesses, the source generator and published consumers are tested separately.

[FileCompatibilityTests](../Tests/HDF.PInvoke.Tests/FileCompatibilityTests.cs) reads fixtures written by HDF5 1.8.22, 1.10.8 and 1.14.3. Each fixture contains a 2 × 3 big-endian integer dataset and a fixed-length string attribute. To reproduce a fixture, compile [reference.c](../Tests/Compatibility/reference.c) with the matching release's `h5cc` and run `./reference write <file.h5>`. Each writer uses the latest format available in its own release.

The coverage script also exchanges files between modern and legacy processes with both version bounds set to `V110`. On Linux x64, CI builds the independent reader with the system HDF5 1.10 toolchain and verifies both outputs. To repeat this check locally, pass `-ReferenceReader /absolute/path/to/reference` to the coverage script. These checks cover the fixture's features. Applications that need other filters, reference types or file-format features should verify their own files with the oldest supported reader.

## Packaging

After collecting verified native assets for all seven default runtime identifiers:

```powershell
./Build/pack.ps1
./Build/testPack.ps1 -Rid win-x64
./Build/testFilters.ps1 -Rid win-x64
```

`Build/pack.ps1` produces separate core and Filters packages and companion symbols. `Build/Package.props` keeps versions and signing settings aligned. Only Filters includes the two plugins and a SHA-256 manifest for each platform. The native tests read independent example files from the pinned HDF Group archive. `Build/testFilters.ps1` tests both filters on .NET 8, .NET 10, .NET Standard and NativeAOT. It checks chunk filter masks, rejection of truncated chunks and reopening files after HDF5 shutdown. Alpine runs the equivalent checks in the consumer container.

The [source inventory](../AddOns/HDF.PInvoke.Filters/Native/sources.json) records archive hashes, selected license terms and notice paths. CMake verifies each download and combines the upstream notices into `filters/LICENSE.txt` under the interop build directory. Configuration fails if the result differs from the [add-on license](../AddOns/HDF.PInvoke.Filters/LICENSE.txt). When updating dependencies, review the selected source files, license terms and generated notice diff before updating the checked-in license. The release script uses the same inventory for archive checksums, license expressions and dependency relationships in SPDX 2.3.

The packaging script checks successful full or exhaustive upstream testing, source pins, file hashes, canonical libraries and licenses. The package includes `README.md` and the combined `LICENSE.txt` at its root; contributor documentation stays in the repository. Native runtime artifacts carry the same combined license once at their root, outside the platform directories. Native builds verify that it contains the full upstream HDF5, zlib and libaec notices. `-RequiredRids` allows an explicitly limited local test package; CI requires all seven targets. Use this script rather than bypassing validation with a direct pack command.

For a local Windows-only build, explicitly select the runtime you have built:

```powershell
./Build/pack.ps1 -RequiredRids win-x64
./Build/testPack.ps1 -Rid win-x64
./Build/testFilters.ps1 -Rid win-x64
```

This produces a partial package for local verification, not the all-platform release artifact. If multiple verified runtimes are staged, pass their identifiers as a PowerShell array to `-RequiredRids`.

The package consumer uses an isolated NuGet cache and an actual PackageReference, without a project reference. It publishes and checks ordinary loading and a separate managed load context. Unix consumer checks also run from a read-only publish directory. CI uploads package artifacts but does not publish to a feed.

## GitHub Releases

Protect the `v*` tag namespace and restrict tag creation to release maintainers. Set the project version, add a matching `## X.Y.Z` section for its numeric prefix to [the release notes](RELEASE_NOTES.md) and review the pinned native dependencies. The assembly version stays at `X.Y.0.0` for the release family. Tag the reviewed commit with `v` followed by the full NuGet package version. The file version uses only the numeric prefix. The informational version includes the complete package version and commit SHA. Branch pushes, pull requests and manual runs only build and validate artifacts.

The tag workflow uses both packages and their symbols that passed the seven-platform matrix. It checks the repository, commit, version, native manifests and portable symbols before staging the release. The release job verifies checksums, requests GitHub build provenance, uploads to a draft, downloads and compares the assets, and checks the tag again before publication. Download both packages, both symbol archives, SPDX component inventory, native build manifests and `SHA256SUMS` together to run `sha256sum --check SHA256SUMS`. The inventory records dependency versions and source revisions. It does not establish whether a security advisory applies to a particular build.

Rehearse the checks from the checkout that produced the package. For a partial local build, pass the same `-RequiredRids` array used for packing.

```powershell
$version = dotnet msbuild Sources/HDF.PInvoke/HDF.PInvoke.csproj -nologo -getProperty:PackageVersion
./Build/testRelease.ps1 -Package "./Build/Artifacts/packages/HDF.PInvoke.$version.nupkg"
```

Retry a failed release job using the original run and artifacts. A retry can complete a draft and only verifies an already published release. Investigate any mismatch. Never move a published tag or replace its files. Use a new patch version for corrections.

### NuGet Trusted Publishing

The `nuget` job in [build.yml](../.github/workflows/build.yml) is disabled in source. Before enabling it, a package owner must configure [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) for the intended GitHub owner, repository, workflow filename `build.yml` and environment `nuget.org`. Protect that GitHub environment with release tag restrictions and required reviewers. Set its `NUGET_USER` variable to the NuGet account name that owns the policy.

Enable the job in a reviewed change that restricts it to the authorized repository and successful stable tag releases. It compares both packages with the published GitHub assets before exchanging a GitHub OIDC token for a short-lived NuGet API key. The NuGet client pushes the package and companion symbols together. If a push partially succeeds, verify which files NuGet accepted before retrying. No long-lived NuGet API key is required.

## Updating dependencies

Update the `Native/hdf5` gitlink and `Build/HDF5.props` together. Update the exact native version required by `Native/Tests/CMakeLists.txt` and review the loader's accepted version family. Re-audit signatures, enums, exported globals and structures against the new headers; a successful compile is insufficient. Review zlib and libaec revision changes and bundled license notices as well.

Managed dependency versions live in `Directory.Packages.props`. Regenerate and review lock files after intentional dependency changes. Re-run native, managed and clean package-consumer tests before proposing a release.

## Alpine/musl builds

Musl builds and package-consumer checks run by default on both architectures. The build uses Bash, CMake, jq and .NET; no Python is required.

`Build/Alpine/runAlpine.sh` runs the official .NET 10.0.403 SDK image for Alpine 3.24 on a native x64 or ARM64 Docker host. It installs build tools in the temporary container, then invokes `runChecks.sh` as an unprivileged user. Use a checkout writable by that user. The build phase runs the native suite, ABI checks and managed tests. The consumer phase restores the staged package and exercises JIT, legacy and NativeAOT applications from read-only publish directories.

```sh
bash Build/Alpine/runAlpine.sh build
# After downloading/building the NuGet package:
bash Build/Alpine/runAlpine.sh consumer
```

The container builds native sources on its Linux filesystem and copies native assets, test summaries and detailed test logs back into the checkout. The loader recognizes musl from the .NET runtime identifier, including distribution-specific identifiers such as `alpine.3.x-x64`, and otherwise from the libc mapped into the process; it does not probe a glibc runtime directory on musl. Publishing for Alpine must use `linux-musl-x64` or `linux-musl-arm64`.

Musl builds set [CMAKE_PLATFORM_NO_VERSIONED_SONAME](https://cmake.org/cmake/help/latest/variable/CMAKE_PLATFORM_NO_VERSIONED_SONAME.html) so the high-level library depends on the same unversioned core filename used by the managed loader. Copying versioned symlink aliases into separate package files otherwise allows musl to load two independent HDF5 cores, causing high-level calls to reject identifiers created by the first core. The package therefore requires neither symlinks nor runtime filesystem changes.

Thread safety and SWMR solve different problems. A supported thread-safe native variant would need to disable the high-level library and adjust the package/API contract accordingly. Do not enable `HDF5_ALLOW_UNSUPPORTED` merely to bypass that restriction. For current applications, serialize calls within each process and use the SWMR protocol for concurrent file access by separate processes. Compression filters do not change those synchronization requirements.

## Formatting and API documentation

The root `.editorconfig` defines whitespace and indentation. Run these commands from the repository root after restoring the solution:

```sh
dotnet format whitespace HDF.PInvoke.slnx --no-restore
dotnet format whitespace HDF.PInvoke.slnx --no-restore --verify-no-changes
dotnet build HDF.PInvoke.slnx -c Release --no-restore
```

Keep formatting and documentation changes separate from signature, marshalling and behavior changes. Preserve the native API names. Document public types, methods, parameters, return values, constants and fields with XML comments, including ownership, encoding and callback contracts where relevant. The library emits XML documentation for IntelliSense and packaging; missing public documentation, malformed XML and mismatched parameter documentation fail its build.

Use short comments to explain interop constraints and non-obvious decisions. Helper scripts expose parameter help through `Get-Help ./Build/<script>.ps1 -Full`. PowerShell scripts can be formatted with PSScriptAnalyzer's `Invoke-Formatter`, Bash with `shfmt -ln bash -i 2 -ci`, and workflow YAML with Prettier. Validate Bash with ShellCheck and workflows with actionlint. Do not format or edit the upstream `Native/hdf5` checkout as part of wrapper cleanup.

## Interop and package regression checks

`InteropRegressionTests` covers negative chunk-count status, error-detection settings, identifier-type reference counts, conversion-data pointers, page-buffer outputs, and reverse P/Invoke callback arguments. Append callbacks receive a read-only native pointer to one `ulong` per dataset dimension; filter callbacks receive `IntPtr` addresses for `cd_nelmts` `uint` values, the `size_t` buffer capacity (`size_t*`), and the chunk buffer pointer (`void**`). Read those pointers only during the callback and keep the delegate alive while HDF5 can invoke it. External-link traversal callbacks (`H5L.elink_traverse_t`) receive borrowed UTF-8 `IntPtr` name pointers and an `IntPtr` flags address (`unsigned*`). `H5T.find` returns a native-owned conversion-data pointer; never free it. Page-buffer statistics validate all five arrays before native code can write two counters into each.

`Build/validatePack.ps1` checks the completed archive for the exact requested runtime and manifest sets (`runtimes/<rid>/native/` containing only native shared libraries and `manifests/<rid>/build-info.json` holding verification metadata), the exact managed framework groups, parseable XML API documentation, matching package metadata and README, native source pins, full-suite test records, native hashes and the combined root license. `Build/testPackValidation.ps1` checks rejection of missing managed/native/manifest/license files, altered licenses, duplicate runtime licenses, extra documentation, corrupt API documentation and README, incorrect framework or license metadata, unexpected managed assets, corrupt libraries, extra RIDs, unverified runtime or manifest files, wrong source pins and failed test records. A local `-RequiredRids` selection excludes other staged supported RIDs consistently on every operating system. `Build/testPackSelection.ps1` switches repeatedly between partial and combined packages to detect stale incremental-pack output; the project tracks the RID/file selection as a pack input.

Clean consumers map `HDF.PInvoke` and `HDF.PInvoke.Filters` exclusively to the local candidate feed and use isolated caches. They reopen and read a compressed UTF-8-named dataset written with `H5DO.append`, exercising both libraries and zlib, then check load contexts and shutdown ordering in separate processes. GitHub Actions keeps `nuget-packages-candidate` separate from the final `nuget-packages` artifact; the final job depends on all seven consumer checks and validates the archive again.
