# Security policy

## Reporting a vulnerability

For a suspected security issue in the [profix898/HDF.PInvoke fork](https://github.com/profix898/HDF.PInvoke), email [codedev@profix898.de](mailto:codedev@profix898.de) privately. Please keep sensitive details, sample files and reproductions out of public issues, discussions and pull requests.

For an issue in the native HDF5 library, use [The HDF Group’s vulnerability disclosure process](https://ssp.hdfgroup.org/policy/Vulnerability_Disclosure_Policy). If the issue also affects a package distributed by this fork, please notify the fork maintainer so the packaged binaries can be assessed.

## What to include

- The HDF.PInvoke package version or commit and where you obtained it.
- The operating system, process architecture, .NET runtime and binding target, if known.
- The HDF5 version reported by `H5.get_libversion` and whether the application loads bundled or external native libraries.
- The affected API, observed impact, and minimal steps to reproduce with synthetic data. Remove credentials, private paths and confidential datasets. Arrange a private transfer before sending sensitive files.
- For a dependency scanner report, the advisory identifiers, component name, file path and detected version.

## Handling HDF5 data

HDF.PInvoke calls native code in the application process. Keep native libraries and plugins in trusted locations. For untrusted files, use a separate process with restricted permissions and resource limits. Only pass complete, trusted serialized buffers to decoders such as `H5S.decode` and `H5P.decode` that accept no native length argument.

Applications that configure their own native library directory must update those binaries separately. When checking an advisory, verify the library loaded by the process as well as the managed package version.
