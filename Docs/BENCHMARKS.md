# HDF.PInvoke package benchmarks

Run the comparison on Windows x64 with PowerShell 7.4+, .NET Framework 4.8 or later, the .NET 8 runtime, the .NET 11 SDK and its Windows NativeAOT linker prerequisites. Use an otherwise idle machine and run outside the debugger. The published 1.10.11 package provides Windows native binaries. The full comparison therefore uses Windows x64.

```powershell
$version = dotnet msbuild Sources/HDF.PInvoke/HDF.PInvoke.csproj -nologo -getProperty:PackageVersion
./Build/benchmark.ps1 -CurrentPackage "./Build/Artifacts/packages/HDF.PInvoke.$version.nupkg"
```

The runner downloads the pinned 1.10.11 package from nuget.org and checks its SHA-256. Use `-BaselinePackage <path>` for an existing copy. Both packages are extracted separately. Each worker compiles against one managed asset and runs with that release's native binaries. The solution project builds the modern workload code against the checkout for development. The comparison command uses the specified packages, including the exact `netstandard2.0` DLL for the legacy cases.

## What to compare

| Question | Compare |
|---|---|
| What changes for an existing Framework application? | `old-framework` and `legacy-framework`. Both target net472 and run on the installed Framework CLR. The published 1.10.11 wrapper ships native HDF5 1.14.3. Both managed and native code change when upgrading. |
| What does the modern binding change? | `legacy-net8` and `modern-net8`. Both run on .NET 8 against the same HDF5 2.3.0 native binaries. |
| What does NativeAOT change? | `modern-net11` and `aot-net11`. Both target .NET 11 and consume the same net8.0 wrapper asset. The benchmark measures steady-state execution. |
| What does a checked convenience API cost? | Within a modern worker, compare `.span` with the corresponding pointer operation at the same size. For variable-length text, compare `.helper` with `.manual` on the same worker. |

## Workloads

- **Contiguous datasets:** transfer 1, 1,024 and 131,072 doubles in each direction (8 B, 8 KiB and 1 MiB). All variants use preallocated buffers and a fixed pointer for the common cases. Modern workers also run the checked span overloads.
- **Selections and storage:** read every fourth integer of a 16,384-element dataset into packed memory. Separately, read a chunked, Deflate-6 dataset and overwrite and flush its 1 MiB payload. The deterministic numeric pattern is compressible. The read is warm, and the write includes an HDF5 file flush. Filesystem caches remain enabled.
- **Attributes and metadata:** read and write integer attributes with 1 and 256 elements, and open and close a dataset by name.
- **Strings:** transfer 1 and 128 multilingual strings. Fixed-width cases transfer prepared 32-byte UTF-8 slots. Variable-length cases include managed encoding or decoding, creating the pointer table, and freeing pins or reclaiming HDF5 allocations. Both new bindings also run the public UTF-8 helpers.

Use `-InvestigationOnly -Rounds 6` for the two Framework workers and the metadata and 128-string workloads. The Framework controls call the same four HDF5 exports through identical pointer-only P/Invoke declarations. The open/close control uses a pre-encoded name. `metadata.open-close` reopens a dataset with an outstanding handle, while `metadata.last-handle` opens and closes its only dataset handle with the file still open. The direct string read uses the same allocation and decoding loop as the wrapper measurement. The direct transfer uses a preallocated pointer table and times only HDF5 read and reclaim, with an untimed check of the stored strings.

File creation, handle setup, source generation and correctness checks occur outside timing. Before each batch, the worker initializes the source or clears the destination. After each batch it checks the transferred contents or round-trips the strings. All timed HDF5 calls check their status. These measurements cover repeated operations on open files and handles. They do not measure startup, cold storage reads, crash-durable disk writes or concurrent access.

## Results

The default run starts three fresh processes per variant and rotates their order between rounds. Each workload warms up and calibrates its iteration count to approximately 40 ms or longer, then records five batches. Adjust `-Rounds`, `-Samples` and `-Milliseconds` for a longer run. Only one benchmark worker runs at a time.

The runner prints a unique directory under `Build/Artifacts/benchmarks`. Open `report.md` for a side-by-side table with matched-runtime ratios. The directory also contains the environment and package hashes, worker identity logs, every measured batch, per-process medians in `rounds.csv` and the median of those medians in `summary.csv`. The report displays microseconds per operation. The CSV files use nanoseconds per operation and a decimal point. `RatioToOld` is elapsed time divided by the 1.10.11 median for the same workload. Values above 1 indicate a slowdown. Rows exclusive to 2.3 have no old ratio. The allocation column reports managed bytes on the calling thread when the CLR provides a counter. Native HDF5 allocations are outside that measurement.

Use the low and high process medians to judge run-to-run variation. For a suspected regression, repeat the affected comparison with more rounds on the same host and inspect the raw batches. A release-to-release result includes differences in native HDF5 version and build options.

### Reference measurements for the validated 2.3.0 package

These steady-state medians are from an Intel Core i7-12700KF running .NET Framework 4.8, .NET 8.0.34 and .NET 11.0.0. Six rounds put each worker in each execution slot once, with five timed batches per workload per round. Values are microseconds per operation.

| Workload | 1.10.11 Framework | 2.3 Framework | 2.3 legacy on .NET 8 | 2.3 modern on .NET 8 | .NET 11 JIT | .NET 11 NativeAOT |
|---|---:|---:|---:|---:|---:|---:|
| Read 1 MiB of doubles | 44.34 | 45.38 | 44.06 | 44.87 | 44.63 | 43.35 |
| Write 1 MiB of doubles | 46.34 | 45.96 | 45.07 | 46.07 | 46.30 | 46.94 |
| Read every fourth integer | 17.35 | 17.39 | 17.53 | 17.48 | 17.39 | 17.43 |
| Write a scalar attribute | 0.265 | 0.313 | 0.313 | 0.315 | 0.307 | 0.313 |
| Open and close a dataset by name | 1.016 | 1.758 | 1.701 | 1.218 | 1.214 | 1.241 |
| Read and decode 128 variable-length strings manually | 21.67 | 31.81 | 27.07 | 27.47 | 27.54 | 28.52 |

On .NET 8 the modern binding reduced dataset open/close time by 28% compared with the legacy binding, and managed allocation fell from 96 bytes per operation to zero. The Framework upgrade showed a 73% slowdown on the same operation. On the modern binding a checked span read took 0.568 µs for one double and 45.736 µs for 1 MiB, compared with 0.316 µs and 44.865 µs using a pointer.

The variable-length UTF-8 write helper traded throughput for lower managed allocation in this run. Writing 128 strings on modern .NET 8 allocated 3,400 bytes per operation and took 3.90 ms. Manual encoding and pinning allocated 14,384 bytes and took 2.23 ms. Both paths verified the same strings after the batch.

### Isolating dataset-open and variable-length read costs

The following focused runs used the Framework CLR on the same host, with six rounds and five samples. The before and after 2.3 packages contained byte-identical native libraries. Only the legacy managed binding and its XML documentation were replaced in the candidate. Times are median microseconds per operation.

| Framework workload | 1.10.11 in the after run | 2.3 before | 2.3 after |
|---|---:|---:|---:|
| Reopen and close an already-open dataset by name | 1.015 | 1.728 | 1.267 |
| Same reopen via direct pointer imports | 0.987 | 1.213 | 1.233 |
| Open and close the only dataset handle by name | 5.187 | 6.308 | 5.692 |
| Same last-handle operation via direct imports | 5.165 | 5.639 | 5.685 |
| Read, decode and reclaim 128 strings through the wrapper | 21.992 | 31.812 | 31.597 |
| Direct read, same managed decoding loop, direct reclaim | 21.980 | 32.010 | 31.552 |
| Direct read and reclaim with a reused pointer table | 13.703 | 23.147 | 23.458 |

Encoding the dataset name into a bounded stack buffer reduced the candidate's short-name reopen time by 27% and managed allocation from 96 bytes to zero. After the change, the remaining old-to-new difference was 0.252 µs through the wrappers and 0.246 µs through direct imports. Closing the last dataset handle costs more on both native libraries and shows a smaller relative difference between packages.

The 128-string read gap was 9.605 µs through the wrappers, 9.572 µs with identical direct imports and managed decoding, and 9.755 µs with only read and reclaim timed. This places the observed regression in the packaged native read/reclaim path to measurement precision. These controls compare two native builds and do not distinguish individual HDF5 changes, build settings, or read time from reclaim time. The public UTF-8 read helper also provides allocation tracking and cleanup on failure, so it is a separate workload.
