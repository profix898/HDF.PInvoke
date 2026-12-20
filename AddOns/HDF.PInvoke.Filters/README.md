# HDF.PInvoke.Filters

This optional package adds Zstandard and LZF to HDF.PInvoke. It requires the exact same version of the core package (including any prerelease suffix) and supplies prebuilt plugins for Windows x64 and ARM64, Linux x64 and ARM64 with glibc or musl, and macOS ARM64. Deflate and SZIP are already included in HDF.PInvoke.

The minimum supported .NET Framework project target is **4.6.1 (`net461`)**. Use a 64-bit process. With SDK-style projects and PackageReference, referencing `HDF.PInvoke.Filters` also deploys the native HDF5 libraries, even without an explicit runtime identifier. See the [legacy deployment guide](https://github.com/profix898/HDF.PInvoke/blob/master/Docs/LEGACY.md) for runtime requirements.

See the [filter guide](https://github.com/profix898/HDF.PInvoke/blob/master/Docs/FILTERS.md) for installation, complete read and write examples, and troubleshooting.

## Choosing a filter

| Filter | HDF5 ID | Example for a chunked dataset creation property list |
| --- | ---: | --- |
| Zstandard | 32015 | `Zstandard.SetFilter(dcpl, level: 3)` |
| LZF | 32000 | `LZF.SetFilter(dcpl)` |

Zstandard defaults to level 3. Negative levels favor speed and zero selects the codec default. LZF has no compression level. HDF5 can store individual LZF chunks unfiltered when compression does not reduce their size.

## Reading datasets

```csharp
using HDF.PInvoke.Filters;

if (H5Filters.RegisterAll() < 0)
    throw new InvalidOperationException("Could not register HDF5 filters.");
```

Register before opening the dataset. To load a single module, use its `Register()` method instead, for example `LZF.Register()`. If registration fails partway through, earlier registrations remain active. Read with the usual HDF5 APIs. Call again after `H5.close()` if you reopen HDF5. The plugin stays loaded for the process lifetime.

On Windows, load a single `hdf5.dll` in the process. Initial registration rejects multiple loaded copies because a plugin could resolve its imports against a different core. Avoid mixing plugins that claim the same filter ID. Serialize calls to HDF5 across the application.

## Writing datasets

On a dataset creation property list, configure chunking and then the filter. Pass that list to `H5D.create`. This example uses a one-dimensional dataset with 1,024 elements per chunk.

```csharp
if (H5P.set_chunk(dcpl, 1, new ulong[] { 1024 }) < 0 ||
    Zstandard.SetFilter(dcpl, level: 3) < 0)
    throw new InvalidOperationException("Could not configure Zstandard.");
```

`SetFilter` registers the plugin automatically. For LZF, use `LZF.SetFilter(dcpl)` in place of `Zstandard.SetFilter(dcpl, level: 3)`. Every reader needs a decoder for the filter ID actually stored in the file. Files compressed with Zstd inside Blosc or Blosc2 require the corresponding external plugin.

## Deployment

Both plugins run native code in the application process. Load plugins only from trusted locations. For untrusted files, consider isolating HDF5 reads in a separate process with memory and CPU limits.

Use the bundled native HDF5 libraries. Keep the plugin beside the matching native core when deploying manually. The codecs are linked into their respective plugins. Preserve the package’s `LICENSE.txt` when redistributing the binaries.
