# HDF.PInvoke.Filters

This optional package adds the HDF Group’s Zstandard filter (ID 32015) to HDF.PInvoke. It brings in the core package and supplies prebuilt plugins for Windows x64 and ARM64, Linux x64 and ARM64 with glibc or musl, and macOS ARM64. Deflate and SZIP are already included in HDF.PInvoke.

The minimum supported .NET Framework project target is **4.6.1 (`net461`)**. Use a 64-bit process. With SDK-style projects and PackageReference, referencing `HDF.PInvoke.Filters` also deploys the native HDF5 libraries, even without an explicit runtime identifier. See the [legacy deployment guide](https://github.com/profix898/HDF.PInvoke/blob/master/Docs/LEGACY.md) for runtime requirements.

## Reading Zstandard datasets

```csharp
using HDF.PInvoke.Filters;

if (Zstandard.Register() < 0)
    throw new InvalidOperationException("Could not register Zstandard.");
```

Register before opening the dataset. Read with the usual HDF5 APIs. Call again after `H5.close()` if you reopen HDF5. The plugin stays loaded for the process lifetime. Avoid mixing plugins that claim the same filter ID. Serialize calls to HDF5 across the application.

## Writing Zstandard datasets

On a dataset creation property list, configure chunking and then the filter. Pass that list to `H5D.create`. This example uses a one-dimensional dataset with 1,024 elements per chunk.

```csharp
if (H5P.set_chunk(dcpl, 1, new ulong[] { 1024 }) < 0 ||
    Zstandard.SetFilter(dcpl, level: 3) < 0)
    throw new InvalidOperationException("Could not configure Zstandard.");
```

`SetFilter` registers the plugin automatically. Level 3 is the default. Every reader needs a compatible Zstandard filter. Files compressed with Zstd inside Blosc or Blosc2 require the corresponding Blosc plugin.

Use the bundled native HDF5 libraries. Keep the plugin beside the matching native core when deploying manually. See LICENSE.txt for redistribution terms.
