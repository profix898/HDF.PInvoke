# Release notes

## 2.3.0

HDF.PInvoke 2.3.0 provides C# bindings for native HDF5 2.3.0. One NuGet package contains both managed targets and the HDF5 core and high-level libraries with Deflate (zlib) and SZIP (libaec) encoding and decoding for Windows x64/ARM64, Linux x64/ARM64 (glibc 2.28+ and musl), and macOS ARM64.

- **Modern .NET.** The `net8.0` bindings use source-generated native calls and UTF-8 marshalling. Dataset and attribute I/O accept spans over application buffers. The bindings support trimming, single-file deployment and NativeAOT.
- **Legacy .NET.** The `netstandard2.0` bindings support applications targeting .NET Framework 4.6.1 or later and standalone Mono. Windows x64 tests use the installed .NET Framework 4.8 family runtime. The package deploys the native libraries for SDK-style .NET Framework applications, including projects without an explicit runtime identifier. See the [legacy guide](LEGACY.md).
- **HDF5 APIs.** The bindings cover multi-dataset and direct-chunk I/O, object tokens and references, selection utilities, event sets, and the high-level dataset, dimension-scale, image, packet-table and table APIs. HDF5 2.3 exposes internal worker controls for eligible dataset reads and capability flags for version-three filter registrations. See the [API inventory](API_COVERAGE.md).
- **Input validation.** Names and paths containing embedded NULs or malformed UTF-16 now raise `ArgumentException`. See [behavior changes when migrating from 1.10](MIGRATION.md#behavior-changes-even-when-recompilation-succeeds).
- **Variable-length UTF-8 strings.** Both targets read and write scalar strings and arrays on datasets and attributes, including existing objects with an ASCII datatype. On .NET 8 and later, applications can also write scalar UTF-8 bytes, reuse string buffers and visit borrowed UTF-8 spans. See the [string examples](STRINGS.md).
- **External filters.** Both targets accept native filter descriptors through `H5Z.register(IntPtr)`. The separate `HDF.PInvoke.Filters` package supplies Zstandard and LZF. Other external codecs require a [compatible plugin](FILTERS.md#external-filter-plugins).
- **Loading and callbacks.** Native calls and predefined identifiers use the same HDF5 core. Applications can configure a private installation before first use. Registered callbacks stay rooted for their native lifetime. With automatic shutdown enabled, the wrapper closes HDF5 during managed process exit when persistent callbacks are registered. For callback ownership, buffer sizing and loader behavior, see the [advanced guide](ADVANCED.md).

Applications migrating from the published 1.10.11 wrapper must recompile. Review native boolean widths, C integer fields, UTF-8 strings, callback signatures and any custom native deployment. The [migration guide](MIGRATION.md) lists the affected APIs and the changes callers need to make.

## 1.10.11

- HDF5 1.10.x is no longer supported
- This release includes 1.14.3 binaries with 1.10 API compatibility
- Remove globals that are no longer available
- Version APIs for H5L and H5S calls
- Solution and project updates for VS 2022
- Updates paket version

## 1.10.6.1

- Fixed the documentation link.

## 1.10.6.0

- Updated native dependencies (HDF5 1.10.6)

## 1.10.5.2

- Bugfix for https://github.com/HDFGroup/HDF.PInvoke/issues/161.

## 1.10.5.1

- Bugfix for https://github.com/HDFGroup/HDF.PInvoke/issues/154.

## 1.8.21.1

- Bugfix for https://github.com/HDFGroup/HDF.PInvoke/issues/154.

## 1.8.21.0

- Updated native dependencies (HDF5 1.8.21)

## 1.10.5.0

- Updated native dependencies (HDF5 1.10.5)
- New chunk info functions H5Dget_chunk[info,info_by_coord], H5Dget_num_chunks
- New object header minimization functions H5[F,P][g,s]et_dset_no_attrs_hint

## 1.10.4.0

- Updated native dependencies (HDF5 1.10.4)

## 1.10.3.0

- Updated native dependencies (HDF5 1.10.3)
- API versioning for H5O[get_info*,visit*]
- Moved H5DO[read,write]\_chunk to H5D[read,write]\_chunk
- General performance improvements (native library)

## 1.10.2.0

- Updated native dependencies (HDF5 1.10.2)
- VDS H5P.[g,s]et_virtual_prefix
- Fixed H5F.get_file_image() declaration (thanks polivbr)

## 1.8.20.0

- Updated native dependencies (HDF5 1.8.20)

## 1.10.1.0

- Updated native dependencies (HDF5 1.10.1)
- New functions for metadata cache image handling
- MDC H5P.set_evict_on_close
- New functions for file space management (page buffering, paged aggr.)

## 1.8.19.0

- Updated native dependencies (HDF5 1.8.19)
- New H5PL functions
- H5DOread_chunk
- H5Dget_chunk_storage_size

## 1.8.18.0

- Updated native dependencies (HDF5 1.8.18)

## 1.10.0.4

- Added missing predefined datatypes (INTEL, MIPS, VAX)
- Added the CMake configuration files for building the native dependnecies
- The native dependencies included were built as RelWithDebugInfo (PDBs are included)

## 1.8.17.8

- Added missing predefined datatypes (INTEL, MIPS, VAX)
- Added the CMake configuration files for building the native dependnecies
- The native dependencies included were built as RelWithDebugInfo (PDBs are included)
