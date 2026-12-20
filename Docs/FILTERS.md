# HDF5 filter plugins

A dataset’s filter pipeline records filter IDs and parameters in the file. A reader needs compatible native decoders for the filters applied to the chunks it reads. Installing a codec by itself does not register an HDF5 filter.

| Filter | ID | Package | Configure a chunked dataset |
| --- | ---: | --- | --- |
| Deflate | 1 | `HDF.PInvoke` | `H5P.set_deflate(dcpl, 6)` |
| SZIP | 4 | `HDF.PInvoke` | `H5P.set_szip(dcpl, H5Z.SZIP_NN_OPTION_MASK, 8)` |
| LZF | 32000 | `HDF.PInvoke.Filters` | `LZF.SetFilter(dcpl)` |
| Zstandard | 32015 | `HDF.PInvoke.Filters` | `Zstandard.SetFilter(dcpl, level: 3)` |

## Install the packaged plugins

Use the [local NuGet source](../README.md#quick-start) containing both packages. Filters requires the exact core version, including any prerelease suffix. Replace `PACKAGE_VERSION` with the full version from the download. If you also reference the core directly, update both together. Treat NuGet warning `NU1608` as an error to prevent a direct reference overriding the constraint.

```sh
dotnet add package HDF.PInvoke.Filters --version PACKAGE_VERSION
```

The add-on brings in the core package transitively. If your application already references the core, use the same release for both. The add-on includes native plugins for [all supported platforms](../README.md#supported-platforms). Its registration API works on both managed targets. No `HDF5_PLUGIN_PATH` setting is needed.

The examples use `using System;`, `using HDF.PInvoke;` and `using HDF.PInvoke.Filters;`.

## Read a compressed dataset

Call `RegisterAll` before opening the dataset, then use the usual `H5D.read` overloads. HDF5 obtains the filter pipeline from the dataset. Readers do not configure a compression level. The following example opens the dataset created below in an already open `file` and reads its 4,096 integers on .NET 8+.

```csharp
if (H5Filters.RegisterAll() < 0)
    throw new InvalidOperationException("Cannot register the packaged filters.");

long dataset = H5D.open(file, "samples");
if (dataset < 0)
    throw new InvalidOperationException("Cannot open samples.");

try
{
    int[] samples = new int[4096];
    if (H5D.read<int>(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, samples) < 0)
        throw new InvalidOperationException("Cannot read samples.");

    Console.WriteLine(samples[0]);
}
finally
{
    H5D.close(dataset);
}
```

To load just one module, use `Zstandard.Register()` or `LZF.Register()`. Registration applies to the loaded HDF5 instance. Each call replaces any other implementation of the same ID, including a plugin that HDF5 loaded from its search path. If `RegisterAll` fails on the second plugin, the first remains registered. The add-on retains its native modules for the lifetime of the process. Register again after `H5.close()` if you reopen the library.

## Write a compressed dataset

Start with a writable file identifier named `file`. This example creates four chunks of 1,024 integers each. The chunk dimensions are element counts. Choose dimensions that match the regions your application usually reads together.

```csharp
long space = -1, dcpl = -1, dataset = -1;
try
{
    space = H5S.create_simple(1, new ulong[] { 4096 }, null);
    dcpl = H5P.create(H5P.DATASET_CREATE);
    if (space < 0 || dcpl < 0 ||
        H5P.set_chunk(dcpl, 1, new ulong[] { 1024 }) < 0 ||
        Zstandard.SetFilter(dcpl, level: 3) < 0)
        throw new InvalidOperationException("Cannot configure the compressed dataset.");

    dataset = H5D.create(file, "samples", H5T.STD_I32LE, space, H5P.DEFAULT, dcpl);
    if (dataset < 0)
        throw new InvalidOperationException("Cannot create samples.");

    int[] samples = new int[4096];
    Array.Fill(samples, 42);
    if (H5D.write<int>(dataset, H5T.NATIVE_INT, H5S.ALL, H5S.ALL, H5P.DEFAULT, samples) < 0)
        throw new InvalidOperationException("Cannot write samples.");
}
finally
{
    if (dataset >= 0) H5D.close(dataset);
    if (dcpl >= 0) H5P.close(dcpl);
    if (space >= 0) H5S.close(space);
}
```

`SetFilter` registers the plugin and adds it to the dataset creation property list. Pass that list as the **sixth** argument to `H5D.create`. Changing the list later has no effect on existing datasets. To change compression, create a new dataset and copy the data.

- **Zstandard** is mandatory for each chunk in this pipeline. The default level is 3. Level 0 selects the codec default, and negative levels favor speed. Values outside −131072 through 22 throw `ArgumentOutOfRangeException`.
- **LZF** takes no level. Substitute `LZF.SetFilter(dcpl)` for the Zstandard call. HDF5 may store a chunk without LZF when compression would not reduce its size.

## Diagnose loading and decoding failures

| Symptom | What to check |
| --- | --- |
| Registration throws a loader exception | Check the process architecture and the deployed native assets. On Windows, ensure only one `hdf5.dll` is loaded before initial registration. |
| Registration returns a negative status | Inspect the HDF5 error stack. Register before opening datasets and avoid competing plugins for the same ID. |
| A dataset opens but reading fails | Obtain its creation properties with `H5D.get_create_plist`. Inspect the pipeline with `H5P.get_nfilters` and `H5P.get_filter2`, then close the list with `H5P.close`. Check the decoder for each ID. |
| A new dataset is uncompressed | Verify that you configured chunking, checked each return value and passed the configured list to `H5D.create`. Check whether the filter allows individual chunks to skip compression. |

The add-on first looks beside the loaded HDF5 core, including a private directory set with `NativeDependencies.Configure`. It then searches the assembly and application directories, including `runtimes/<rid>/native`. Modern .NET also supports resolving the module through the runtime’s native asset search. For manual deployment keep each plugin beside its matching HDF5 core. Serialize HDF5 calls across the application, including registration.

## External filter plugins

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

## Maintaining the native sources

[The filter source manifest](../AddOns/HDF.PInvoke.Filters/Native/sources.json) pins each GitHub source archive by commit and SHA-256. GitHub may regenerate an archive with different bytes for the same commit. If verification fails, compare the extracted source tree and license files with the pinned upstream commit before updating the checksum. Keep verification enabled.
