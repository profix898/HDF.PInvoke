# Security policy

## Reporting a vulnerability

If you discover a security vulnerability in [HDF.PInvoke](https://github.com/HDFGroup/HDF.PInvoke), please report it privately to [security@hdfgroup.org](mailto:security@hdfgroup.org). Please do not disclose vulnerabilities through public GitHub issues, discussions or pull requests.

For vulnerabilities in the native HDF5 library, please use [GitHub Security Advisories for HDF5](https://github.com/HDFGroup/hdf5/security/advisories/new).

For more information, including the PGP key for encrypted reports, see [The HDF Group’s Vulnerability Disclosure Policy](https://ssp.hdfgroup.org/policy/Vulnerability_Disclosure_Policy).

## What to include

- The HDF.PInvoke package version or commit and where you obtained it.
- The operating system, process architecture, .NET runtime and binding target, if known.
- The HDF5 version reported by `H5.get_libversion` and whether the application loads bundled or external native libraries.
- The affected API, observed impact, and minimal steps to reproduce with synthetic data. Remove credentials, private paths and confidential datasets. Arrange a private transfer before sending sensitive files.
- For a dependency scanner report, the advisory identifiers, component name, file path and detected version.

## Handling HDF5 data

HDF.PInvoke calls native code in the application process. Keep native libraries and plugins in trusted locations. For untrusted files, use a separate process with restricted permissions and resource limits. Only pass complete, trusted serialized buffers to decoders such as `H5S.decode` and `H5P.decode` that accept no native length argument.

Applications that configure their own native library directory must update those binaries separately. When checking an advisory, verify the library loaded by the process as well as the managed package version.
