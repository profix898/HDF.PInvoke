# HDF.PInvoke: integration and contributor guide

This guide covers the modern `net8.0` implementation, native builds and package contributions. Start with [README.md](../README.md) for installation and API examples. See [LEGACY.md](LEGACY.md) for .NET Standard and .NET Framework integration.

See [UTF-8 strings](STRINGS.md) for dataset and attribute transfers and [filter plugins](FILTERS.md) for compression and deployment.

## Repository layout

| Path | Purpose |
| --- | --- |
| `Sources/HDF.PInvoke` | Signed net8.0 and netstandard2.0 bindings and NuGet package |
| [`AddOns`](../AddOns/README.md) | Optional compression filters and ROS3 CMake options for a private build |
| [`Tests/Benchmarks`](../Tests/Benchmarks) | Package comparison workloads run by [benchmark.ps1](../Build/benchmark.ps1) |
| [`Tests/Data`](../Tests/Data) | HDF5 compatibility fixtures and their independent C reader and writer |
| `Tests/HDF.PInvoke.Tests` | Integration tests against real native HDF5 |
| [`Tests/HDF.PInvoke.LoaderTests`](../Tests/HDF.PInvoke.LoaderTests) | Console application for isolated loader, ABI, shutdown and stress scenarios |
| [`Tests/PackageConsumers`](../Tests/PackageConsumers) | Consumer templates restored and published against the built NuGet packages |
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

### Using a private ROS3 build

The read-only S3 driver is compiled into HDF5. To use it, build the core and high-level libraries together with the AWS dependencies and pass `-DHDF5_ENABLE_ROS3_VFD=ON` after the initial CMake cache argument. Call `NativeDependencies.Configure(absoluteDirectory)` before any other HDF5 call, including `H5FD.is_ros3_available()`. The probe loads the selected core and checks for the driver without contacting S3. All property lists and file handles must belong to this same HDF5 instance.

On either managed target, initialize `H5FD.ros3_fapl_t` with `version = H5FD.CURR_ROS3_FAPL_T_VERSION` and leave `authenticate` at zero for anonymous reads. Pass the structure by reference to `H5P.set_fapl_ros3` on a fresh `H5P.FILE_ACCESS` list. Set any endpoint, session token or block cache options on that list before passing it to `H5F.open` with `H5F.ACC_RDONLY`. Check every return value and close the file and property list. Missing driver exports throw `PlatformNotSupportedException`.

Treat the configuration, property list copies and token buffers as credentials. The getters return null-terminated UTF-8 bytes and can truncate to the supplied buffer. Allocate `H5FD.ROS3_MAX_SECRET_TOK_LEN + 1` bytes for a token. The wrapper returns a negative status for an unset token and rejects replacing an existing token. Use a fresh list when rotating credentials. To run the offline property-list tests against a private build, set `HDF5_NATIVE_PATH` to its absolute library directory and `HDF5_TEST_ROS3=1`, then run `dotnet test Tests/HDF.PInvoke.Tests --filter FullyQualifiedName~Ros3Tests`.

## ABI and marshalling rules

`hid_t` is 64-bit; native booleans use one byte. C `long` and `unsigned long` use `System.Runtime.InteropServices.CLong` and `CULong` where their width differs between Windows and Unix; `lib/net8.0` forwards both types to the BCL so `.NET Standard 2.0` libraries unify cleanly on modern runtimes. Never substitute a C# `long` merely because a C declaration says `long`.

Strings are UTF-8. The `net8.0` assembly enables `[assembly: DisableRuntimeMarshalling]`. Shared forward declarations use `[LibraryImport(..., StringMarshallingCustomType = typeof(StrictUtf8Marshaller))]` with `[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]`, avoiding per-call heap allocations for typical UTF-8 names, while `Interop/Modern/*.Span.cs` exposes zero-copy `Span<T>` / `ReadOnlySpan<T>` overloads and truncation-free UTF-8 `string` getters (`stackalloc` fast path with pooled retry) on `.NET 8+`. Managed `StringBuilder` output overloads rent zero-cleared pooled byte buffers and decode directly into the builder without intermediate string allocations. Input strings such as object names and paths must convert exactly. An embedded NUL or malformed UTF-16 raises `ArgumentException` instead of addressing a different object. Only `H5E.push` replaces malformed text, so that reporting an error cannot fail. Native lengths remain byte counts, and raw byte-array overloads require correctly sized, NUL-terminated buffers. Synchronous iteration, scatter and error-walk callbacks (`CallbackBridge`, `ErrorWalk`, `H5D.iterate`) use `[UnmanagedCallersOnly]` bridges on `.NET 8+` with exception capture/rethrow; stored and asynchronous `[UnmanagedFunctionPointer]` callbacks use blittable scalar/`IntPtr` signatures and must remain rooted while native code can invoke them. User-defined link (`H5L.register`) and filter (`H5Z.register`) registrations copy their UTF-8 descriptions/names into owned memory and retain their callbacks until successful replacement, unregistration or explicit library shutdown (`H5.close()`). `H5.atclose` rejects callbacks from collectible `AssemblyLoadContext`s because native HDF5 cannot unregister close hooks before context unload. Property-list callbacks, error-stack handlers and datatype conversion callbacks stay rooted until a successful `H5.close()`. In long-running processes, reuse cached static delegate instances to avoid retaining a new delegate with each registration. Event sets retain their current callbacks through replacement or final closure. Stored managed callbacks must belong to a non-collectible assembly load context. Error stacks can copy a handler and event sets can have multiple native references. Keep caller-owned callback state valid for as long as HDF5 may access it. Optional driver functions are resolved only when requested and report unsupported features explicitly.

For deterministic shutdown, call `H5.close()` after the final user of the library finishes. Successful persistent callback registration also installs a managed process-exit handler so native HDF5 can invoke those callbacks while the CLR is still running. A successful early `H5.dont_atexit()` leaves shutdown under application control. Abrupt process termination bypasses normal shutdown handlers.

The UTF-8 string helpers use an HDF5 variable-length string memory datatype. For a fixed-length string dataset or attribute, use the regular read/write API with its fixed-length datatype and respect its character set and padding. For name-length and rank queries use `H5A.get_name(id, IntPtr.Zero, (byte[]?)null)` and `H5S.get_simple_extent_ndims(id)`.

The packaged core exports `HDFPinvoke_push_message` from [ErrorMessage.c](../Native/ErrorMessage.c). The platform C compiler calls variadic `H5Epush2` with a constant `"%s"` format, so .NET and NativeAOT pass only fixed arguments and percent signs remain literal. Private HDF5 builds must include this source in their shared core for `H5E.push`. A stock library without the adapter raises `EntryPointNotFoundException` when this method is called.

Span overloads validate coordinate counts and buffer capacity before calling native APIs that cannot see the span length. They use the HDF5 memory datatype size to calculate the required bytes. Typed iteration additionally requires an exact match between `sizeof(T)` and the native element size because its callback exposes each element as `ref T`.

For sparse selections, reserve storage through the last element of the row-major bounding box, including selection offsets. Use `H5S.get_regular_hyperslab` to retrieve a regular selection’s start, stride, count and block size. Each requested output needs one value per dimension. Use an empty span to omit an output.

An attribute with a null dataspace or a zero-length extent accepts an empty span for reads and writes. A scalar attribute needs room for one element. With an empty selection, `H5D.fill` and `H5D.iterate` accept empty spans and iteration invokes no callbacks.

The validation checks add metadata queries without copying element buffers or allocating managed storage on the successful core I/O path. Callers who already validate their buffers and need the lowest overhead can use the pointer overloads.

The packaged build can report managed validation failures on the HDF5 error stack through `HDFPinvoke_push_message`. Without this adapter, validation still returns a negative status but cannot push a diagnostic. Failures from native functions also stay on the stack while the wrapper releases its temporary identifiers. Read them with `H5E.walk` or `H5E.print` before the next HDF5 call.

For dataset reads and writes, use `H5S.BLOCK` as the memory space to pack an explicit file selection contiguously. Use `H5S.PLIST` as the file space to apply a transfer property list selection. First configure a non-default transfer list with `H5P.set_dataset_io_hyperslab_selection`. Passing an unset selection to raw pointer or multi-dataset calls can crash HDF5. Single-dataset span calls check for the presence of the HDF5 2.3 `dset_io_selection` pointer and reject missing or unexpected property layouts. HDF5 has no public getter for the selection geometry. With `H5S.PLIST` and either `H5S.ALL` or `H5S.BLOCK` memory, span overloads conservatively require capacity for the entire dataset. Supply an explicit memory dataspace to use a smaller buffer.

### Raw chunks and encoded buffers

The array and span overloads of the chunk functions query the dataset rank on every call to check the offset length. For loops over many small chunks, use `read_chunk` and `write_chunk` with `ref offset[0]` and make sure the array holds one coordinate per dimension.

For raw chunks, use the span overload of `H5D.read_chunk2` to query the required size with an empty span. The native call reports the required size even when it skips a read because the buffer is too small. The span overload of `H5D.read_chunk` throws in that case because it has no size output. Palette reads require a valid attached palette index and a rank-two dataset. They read one unsigned byte per element. The pointer overload requires caller-owned storage for the entire palette.

The wrapper cannot validate pointers embedded in unmanaged records, variable-length payload ownership, or the contents of encoded buffers. `H5S.decode` and `H5P.decode` have no native input-length parameter: pass only complete, trusted serialized data. A span pins storage only for the synchronous call; it does not make retained native pointers safe or permit concurrent access to the serial HDF5 build. UTF-8 string getters retry if the native value grows and reject lengths that exceed managed capacity instead of silently truncating.

The ABI probe compares sizes and field offsets from the pinned native headers with managed layouts. The export audit verifies required entry points exist; it does not by itself prove each signature is correct. Integration tests exercise actual calls, buffers, callbacks and data roundtrips.

## UTF-8 strings

Use `H5T.create_variable_utf8_string()` to create the datatype. The `H5D` and `H5A` helpers handle encoding and native memory reclamation. Choose `read_utf8_string` for a scalar and `read_utf8_strings` for a complete array. On .NET 8+, a visitor can inspect borrowed bytes without creating a managed string for each value.

The [UTF-8 guide](STRINGS.md) covers [scalar attributes](STRINGS.md#creating-a-scalar-utf-8-attribute), [string arrays](STRINGS.md#string-arrays), [span overloads and visitors](STRINGS.md#utf-8-spans-and-borrowed-bytes-on-net-8) and [native pointer tables](STRINGS.md#native-utf-8-pointer-tables).

## Filter plugins

Deflate and SZIP are built into the core. For Zstandard or LZF, install `HDF.PInvoke.Filters` and call `H5Filters.RegisterAll()` before opening compressed datasets. To write compressed data, set chunk dimensions and call `Zstandard.SetFilter` or `LZF.SetFilter` on the dataset creation property list.

The [filter guide](FILTERS.md) covers [reading](FILTERS.md#read-a-compressed-dataset), [writing](FILTERS.md#write-a-compressed-dataset), [deployment problems](FILTERS.md#diagnose-loading-and-decoding-failures) and [external plugin discovery and registration](FILTERS.md#external-filter-plugins).

## Native event sets and asynchronous entry points

The wrapper exposes HDF5 event sets (`H5ES`) and the native `*_async` entry points on both managed targets. These functions return native status codes and identifiers. The packaged native VOL connector completes these operations synchronously. Creating an event set does not introduce background I/O or return a .NET `Task`. Deferred execution through a third-party async connector, its threading requirements and its own native dependencies are outside the validated package configuration.

### Resource lifetime

Asynchronous imports deliberately accept `IntPtr` for strings, arrays, data buffers and output values. Automatic string or array marshalling would normally release temporary storage when the import returns, which is too early for a connector that retains those pointers.

| Argument or resource | Caller responsibility |
|---|---|
| Source filename, source function and object names | Supply null-terminated UTF-8 storage and keep it allocated through completion |
| Data buffers and coordinate arrays | Allocate or pin sufficient storage; keep it fixed through completion |
| Output booleans, dimensions and structures | Allocate native-width storage and read it only after completion; C booleans occupy one byte |
| Multi-dataset arrays | Supply native arrays of 64-bit identifiers and pointer-sized buffer addresses, each with at least `count` entries |
| Callback delegates and user state | Keep strong managed roots until operations complete and callbacks are unregistered or their event set closes |
| Object, datatype, dataspace and property-list identifiers | Keep required identifiers alive until the operation completes |
| Modern reference buffers | Preserve the 64-byte reference storage and its owned resources until the reference operation completes |

Use `H5ES.wait` and check both the return status and its `inProgress` and `errorOccurred` outputs. A successful wait call does not necessarily mean every operation completed: a finite timeout can leave operations pending. `H5ES.cancel` is a request and reports operations it could not cancel. Do not free buffers merely because cancellation was requested. `H5ES.NONE` explicitly requests synchronous execution.

`H5O.get_info_by_name_async` writes native object information, whose file-number layout differs between Windows and Unix. Allocate at least 72 bytes on supported platforms and call `H5O.read_info2` after completion to obtain the portable managed representation. Other structure outputs must use the corresponding native layout; the native ABI probe verifies event metadata, reference storage and token-aware link/object layouts.

### Errors and completion callbacks

Inspect `H5ES.get_err_status` and `H5ES.get_err_count` after a failed operation. `H5ES.get_err_info` transfers up to the requested number of records into caller-owned array storage. For a positive returned count, call `H5ES.free_err_info` to release the records' strings and error-stack identifiers, then free the array storage. HDF5 rejects a zero count in `free_err_info`.

Insertion (`H5ES.event_insert_t`) and completion (`H5ES.event_complete_t`) callbacks receive borrowed `IntPtr` addresses to `H5ES.op_info_t` operation metadata, and `H5L.iterate_async` (`H5L.iterate_async_t`) receives borrowed UTF-8 name and `H5L.info2_t` pointers. Copy any text or metadata needed after the callback returns. Do not free these callback strings, close borrowed identifiers, or allow managed exceptions to cross native callback frames. A connector can impose additional restrictions on callback execution and reentrancy; consult its documentation before using it.

### Validation boundary

The integration suite invokes every asynchronous entry point exported by the packaged serial build, checks explicit event-set completion boundaries, and exercises UTF-8 names, dataset I/O, attributes, groups, links, datatype commits and modern references. It runs on modern .NET, .NET Framework and Mono. This validates signatures and the native connector's synchronous path. It does not establish delayed buffer retention, actual background execution, cancellation races or callback delivery from an external async connector. Those require a separately configured connector and tests that force operations to remain pending.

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

`Tests/HDF.PInvoke.Tests` runs the managed integration suite serially because tests share native library state. With `HDF5_NATIVE_PATH` set to the native library directory, run `dotnet test Tests/HDF.PInvoke.Tests -c Release --filter "TestCategory=H5D"` to exercise the dataset group. `Tests/HDF.PInvoke.LoaderTests` runs startup and shutdown scenarios in fresh processes. The packaging scripts use `Tests/PackageConsumers` as templates for applications that restore the actual NuGet packages.

Native builds default to upstream full mode (level 1), which runs the registered suite with reduced stress repetition counts. Use `-TestExpressLevel 0` for exhaustive stress iterations. Packaging accepts levels 0 and 1, not quick/smoke levels 2 and 3. No individual test exclusions are added.

`buildNative.ps1` configures and builds the pinned upstream source, runs its CTest suite, installs/stages the native assets, and builds/runs the ABI probe. It invalidates the previous build manifest before starting. Only a successful run writes the new manifest with source revisions, feature settings, hashes and the upstream test result.

The upstream suite uses full-suite mode with reduced stress repetition (`HDF_TEST_EXPRESS=1`) for enabled components, including C/API, SWMR and high-level tests. Tests for components not built are excluded. CTest entries may include fixtures and internal feature skips; the entry count is not a count of individual assertions. Managed package consumers separately validate compressed core/high-level data round-trips.

`testManaged.ps1` performs a locked restore, Release build, integration tests and separate-process loading checks. These cover automatic and explicit loading, globals-first initialization, a private AssemblyLoadContext, unrelated working directories, invalid/empty libraries, incompatible native versions and rejected configuration changes. Recovery tests retry direct initialization (`H5.open()`), a typed call (`H5F.is_accessible`) and a predefined identifier (`H5T.NATIVE_INT`) after correcting a missing library directory. Package consumers exercise typed-first recovery on NativeAOT, trimmed single-file apps with side-by-side or extracted libraries, .NET Framework and Mono. The ABI contract is in `Build/Native/interop/<rid>/abi-layout.txt`.

CI runs native checks and both managed implementations on Windows/Linux x64 and ARM64 and macOS ARM64. Native Linux jobs cover glibc and musl. Branch and PR builds verify the HDF5 checkout against its pin before reusing a matching native build. Version tags rebuild and test all seven native runtimes from source. Package consumers exercise the modern assembly on .NET 8 and .NET 10 (both JIT and `PublishAot=true` NativeAOT, including transitive `.NET Standard 2.0` type-forwarding), roll the .NET 10 consumer forward to the newest installed runtime, and cover the .NET Standard assembly; trimmed single-file consumers verify both side-by-side native libraries and extraction. Windows x64 and ARM64 exercise the full core deployment matrix for `net462` and `net481`. Windows x64 also tests `net472` and `net48` consumers without a runtime identifier. Linux x64 runs `net462` and `net472` consumers on standalone Mono. See the [Framework validation matrix](LEGACY.md#framework-validation-matrix) for the integration and Filters checks. CI collects the runtimes into a candidate package and runs clean consumers on every target. After validation, download the package and symbols from the `nuget-packages` artifact in GitHub Actions. Failed native tests prevent staging and downstream packaging. Logs are uploaded even on failure; upstream JUnit results are in `Build/Artifacts/tests/<rid>/native-upstream.xml`, and detailed CTest logs are under the native build's `Testing/Temporary` directory.

The integration suite exercises actual native calls, Unicode data, callbacks and ABI regressions. Allocator tests use HDF5 allocation, resizing and freeing as a matched family. Library capability tests verify that the supplied native build requires serialized calls. The ABI probe checks structure layouts; the export audit checks every required import. The `net8.0` target enables `[assembly: DisableRuntimeMarshalling]`, `<IsAotCompatible>true</IsAotCompatible>` (covering trimming, single-file and NativeAOT analyzers) and `<EnablePackageValidation>true</EnablePackageValidation>`; NativeAOT (`PublishAot=true`) is validated in clean package consumers on all seven runtime identifiers.

### Process-wide state and stress tests

The modern and legacy test scripts launch separate processes for HDF5 shutdown registration, free-list limits, datatype locking and converter registration. These settings can outlive individual files or cannot be undone. SZIP tests verify compression and persisted reads with entropy coding and nearest-neighbor coding. They also check that invalid block sizes leave existing filters usable.

GitHub Actions always runs the stress tests. To run them locally, set `HDF5_STRESS=1` before `./Build/testManaged.ps1` and `./Build/testLegacy.ps1`. For Alpine, use `HDF5_STRESS=1 bash Build/Alpine/runAlpine.sh build`.

The stress tests repeat file and dataset operations under garbage collection, count allocations and frees through a custom variable-length memory manager, and access a sparse dataset beyond 32 GiB. A separate single-writer, multiple-reader (SWMR) test starts a reader process after the writer enters SWMR mode. The reader refreshes its view and verifies each flushed batch before acknowledging it. Calls remain serialized within each process. On Windows only, the test disables file locking on the private reader's access property list because its shared byte-range lock would block the writer's flushes. This leaves library defaults unchanged.

### Managed coverage and file interchange

To build and test both bindings with coverage, run `./Build/testCoverage.ps1 -Rid win-x64` or `./Build/testCoverage.ps1 -Rid linux-x64`. On these platforms CI uses the coverage run in place of a separate managed test pass. The script installs a pinned `dotnet-coverage` tool under `Build/Artifacts/coverage-tools` on first use. A separate collection session per binding covers the test host and its isolated loader scenarios. The report checks that both runners were observed and counts only `HDF.PInvoke` for the wrapper rates. Filter consumers, NativeAOT binaries and native HDF5 tests run separately.

Open the per-binding `index.html` files under `Build/Artifacts/coverage/<rid>/<run>/` for class-level results. The Cobertura XML files contain individual line hits. The summary aggregates collector records per class. Partial classes and generated code may share source locations, so these percentages describe instrumented records and cannot be interpreted as unique physical lines. GitHub Actions publishes the reports as `managed-coverage-<rid>` and shows current line and branch coverage for each binding. Generated files (`*.g.cs`) include the .NET import stubs and the legacy generator’s output, including shared code emitted into those files.

[FileCompatibilityTests](../Tests/HDF.PInvoke.Tests/H5F/FileCompatibilityTests.cs) reads fixtures written by HDF5 1.8.22, 1.10.8 and 1.14.3. Each fixture contains a 2 × 3 big-endian integer dataset and a fixed-length string attribute. To reproduce a fixture, compile [reference.c](../Tests/Data/reference.c) with the matching release's `h5cc` and run `./reference write <file.h5>`. Each writer uses the latest format available in its own release.

Variable-length dataset tests use a transfer-specific HDF5 allocation callback to simulate exhaustion at the first, middle and final allocation. The test owns the returned blocks independently of the output slots, checks the native allocation diagnostic and retries the transfer. No allocation switches are required in the shipped library.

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

[CI](../.github/workflows/build.yml) runs automatically on pushes to `master`, pull requests targeting `master` and pushes of tags matching `v*`. Regular branch and pull request builds can reuse verified native runtimes. A push to a feature branch with an open pull request targeting `master` runs CI through that pull request.

Version tags and manual runs build and test all seven native runtimes from source. Pushing `master` and a version tag for the same commit starts two independent runs. Only the tag push can request publication. Use **Actions → build → Run workflow** to validate a branch or tag manually.

### Validate a version before tagging

The `validate-version` job runs the offline version policy tests on every build. For a `v*` tag push, [validateVersion.ps1](../Build/validateVersion.ps1) also checks the actual tag before either native build matrix starts. Invalid tags such as `v2.3`, `v2.3.0-beta1` or `v2.3.0-rc.0` fail here. Tags outside the `v*` pattern do not trigger CI.

The checked-out commit and the current GitHub tag must both match the push event. The validator evaluates both package projects with MSBuild, checks their version properties against the tag, matches the major and minor numbers to [HDF5.props](../Build/HDF5.props) and requires exactly one nonempty release notes section for the numeric version. Release preparation repeats these checks before staging the files for approval.

Run the policy tests and check the intended tag locally before creating it. The offline check uses the current project files and does not require built packages or a remote tag.

```powershell
./Build/testVersion.ps1
$version = dotnet msbuild Sources/HDF.PInvoke/HDF.PInvoke.csproj -nologo -getProperty:PackageVersion
./Build/validateVersion.ps1 -Tag "v$version" -Commit (git rev-parse HEAD)
```

### Configure the approval gate

Before pushing a release tag, protect the `v*` namespace with a repository ruleset that restricts creation, updates and deletion to release maintainers. In **Settings → Environments**, create [the GitHub environment](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments) named `release`. Allow deployments only from selected **tags** matching `v*`. Enable **Required reviewers**, select the maintainers or team and disable administrator bypass. One listed reviewer approves the entire release. Enable **Prevent self-review** when a second maintainer is available.

The workflow checks for required reviewers before requesting approval and checks the [run’s review history](https://docs.github.com/en/rest/actions/workflow-runs#get-the-review-history-for-a-workflow-run) before publishing. A missing environment or empty reviewer list stops publication. The build artifacts remain available for inspection.

### Prepare and review a release

1. Set the version in [Package.props](../Build/Package.props), review the native dependency pins and add a matching `## X.Y.Z` section to [the release notes](RELEASE_NOTES.md). Assembly versions stay at `X.Y.0.0` within a release family. File versions use `X.Y.Z.0`. Informational versions include the full package version and commit SHA.
2. Tag the reviewed commit with `v` followed by the exact package version. Stable tags use `vX.Y.Z`. Pre-release tags append `-beta.N` or `-rc.N` with a positive integer. CI verifies both packages, their symbols, source identity and native manifests after the native, managed, Mono and clean consumer checks pass.
3. Open the tagged run in **Actions**. Review the summary for the commit, release type, destinations, runtime list, package sizes and hashes. Inspect the test logs and both managed coverage reports. Download `release-assets`, read `notes.md` and run `sha256sum --check SHA256SUMS` in the extracted directory. The six checksummed files comprise two packages, two symbol archives, the SPDX dependency inventory and the native build manifests.
4. Choose **Review deployments**, select `release` and approve or reject the candidate. Approval publishes a GitHub pre-release or stable release. The job downloads the reviewed artifact by ID, checks its hashes, requests GitHub provenance, verifies the tag and compares the uploaded files byte for byte before and after publishing the draft. No rebuild occurs after approval.

Retry a failed release job from the original run while its artifact is available. A retry can complete a partial draft. An already published release must match the expected files and release type. Investigate any mismatch and use a new version for corrections. Never move a published tag or replace its assets.

Rehearse release preparation and the summary checks from the checkout that produced the package. For a partial local build, pass the same `-RequiredRids` array used for packing.

```powershell
$version = dotnet msbuild Sources/HDF.PInvoke/HDF.PInvoke.csproj -nologo -getProperty:PackageVersion
./Build/testRelease.ps1 -Package "./Build/Artifacts/packages/HDF.PInvoke.$version.nupkg"
```

### NuGet Trusted Publishing

NuGet publishing is disabled in the workflow source for all versions. Pre-releases always go to GitHub only. The stable release path uses the same approval for both destinations and compares the GitHub assets before requesting a NuGet credential.

To enable stable publishing, a package owner must configure [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) for `HDFGroup/HDF.PInvoke`, workflow `build.yml` and environment `release`. Set the `NUGET_USER` configuration variable on the GitHub `release` environment to the policy owner’s NuGet account name. Set the **repository** variable `ENABLE_NUGET_PUBLISHING` to `true` so the destination is known before approval. Remove the literal `false &&` from the workflow’s `PUBLISH_NUGET` expression in a reviewed change, preserving the repository and stable-version checks. The workflow checks both package IDs before uploading and verifies the indexed packages again after upload. It checks signatures with `dotnet nuget verify` and compares every uncompressed package entry except the repository signature against the approved archive. A duplicate upload succeeds only if the published package contents match. This comparison covers `.nupkg` files, not the separate symbol service.

The login step exchanges GitHub OIDC identity for a short-lived API key. The NuGet client pushes the core package first, then Filters, with their companion symbols. If a push partially succeeds, verify which files NuGet accepted before retrying. No long-lived NuGet API key is required.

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

After packing, run `./Build/testApiCompatibility.ps1` to compare each managed target of both packages with its counterpart in the pinned GitHub release. The candidate filenames and embedded package identities must match the current project version. Filters must depend on that exact core version for both managed targets. Pass `-BaselineDirectory <folder>` to use local copies of the reference packages. The script verifies their SHA-256 hashes, runs SDK ApiCompat on public signatures and parameter names, and compares enum constants and declared struct layouts. Additive APIs are allowed. The native ABI probes separately verify native sizes and offsets. The loader tests also exercise a minimal external HDF5 core without the optional error-message adapter.

On Windows x64, run `./Build/benchmark.ps1 -CurrentPackage <candidate.nupkg> -PreviousPackage <earlier-2.3.nupkg>` to measure name lookup, dataset opens, variable-length UTF-8 transfers and error-stack handling. Supply `-BaselinePackage <1.10.11.nupkg>` for an offline comparison. The report under `Build/Artifacts/benchmarks` compares matching runtimes. Only the manual pointer workloads are available for variable-length strings in 1.10.11. The cleanup and failure pairs isolate the cost of checking an empty stack and saving a populated one. Run on an idle host and inspect round ranges and per-operation managed allocations in `summary.csv` before interpreting small timing differences.

`InteropRegressionTests` covers negative chunk-count status, error-detection settings, identifier-type reference counts, conversion-data pointers, page-buffer outputs, and reverse P/Invoke callback arguments. Append callbacks receive a read-only native pointer to one `ulong` per dataset dimension; filter callbacks receive `IntPtr` addresses for `cd_nelmts` `uint` values, the `size_t` buffer capacity (`size_t*`), and the chunk buffer pointer (`void**`). Read those pointers only during the callback and keep the delegate alive while HDF5 can invoke it. External-link traversal callbacks (`H5L.elink_traverse_t`) receive borrowed UTF-8 `IntPtr` name pointers and an `IntPtr` flags address (`unsigned*`). `H5T.find` returns a native-owned conversion-data pointer; never free it. Page-buffer statistics validate all five arrays before native code can write two counters into each.

`Build/validatePack.ps1` checks the completed archive for the exact requested runtime and manifest sets (`runtimes/<rid>/native/` containing only native shared libraries and `manifests/<rid>/build-info.json` holding verification metadata), the dependency groups, assembly names and target frameworks read from each DLL, parseable XML API documentation, matching package metadata and README, native source pins, full-suite test records, native hashes and the combined root license. `Build/testPackValidation.ps1` checks rejection of missing managed/native/manifest/license files, altered licenses, duplicate runtime licenses, extra documentation, corrupt API documentation and README, incorrect framework or license metadata, unexpected managed assets, corrupt libraries, extra RIDs, unverified runtime or manifest files, wrong source pins and failed test records. A local `-RequiredRids` selection excludes other staged supported RIDs consistently on every operating system. `Build/testPackSelection.ps1` packs the combined runtime set, a single runtime and then the combined set again to detect stale incremental-pack output; the project tracks the RID/file selection as a pack input.

Clean consumers map `HDF.PInvoke` and `HDF.PInvoke.Filters` exclusively to the local candidate feed and use isolated caches. They reopen and read a compressed UTF-8-named dataset written with `H5DO.append`, exercising both libraries and zlib, then check load contexts and shutdown ordering in separate processes. GitHub Actions keeps `nuget-packages-candidate` separate from the final `nuget-packages` artifact; the final job depends on all seven consumer checks and validates the archive again.
