# HDF.PInvoke add-ons

These projects define optional extensions to [HDF.PInvoke](../Sources/HDF.PInvoke/HDF.PInvoke.csproj). Both target .NET 8 and .NET Standard 2.0. The solution and release pipeline build Filters as a separate NuGet package. ROS3 is excluded from both. The core library has no dependency on either project.

## Compression filters

[HDF.PInvoke.Filters](HDF.PInvoke.Filters/README.md) adds Zstandard compression to the existing HDF5 runtime. Deflate and SZIP remain built into the core distribution.

The [Zstandard plugin definition](HDF.PInvoke.Filters/Native/CMakeLists.txt) uses the HDF Group’s filter implementation and statically links Zstandard. The filter uses ID 32015. Its HDF5 dependency must resolve to the same core that owns the application's file handles. On musl, place the plugin beside that core so the relative library search path resolves correctly. The add-on must not distribute another copy of HDF5.

See [external filter plugins](../Docs/ADVANCED.md#external-filter-plugins) for discovery, explicit registration and module lifetime.

## Read-only S3 access

[HDF.PInvoke.ROS3](HDF.PInvoke.ROS3/HDF.PInvoke.ROS3.csproj) is an independent opt-in for applications that need direct reads from object storage. Neither the core package nor the filter project requires the AWS libraries.

The [ROS3 cache settings](HDF.PInvoke.ROS3/Native/HDF5Options.cmake) extend the core HDF5 configuration. The driver is compiled into HDF5, so it needs an isolated build and installation directory containing a matching core and high-level library pair. Keep that pair separate from the default runtime. Select its directory with `NativeDependencies.Configure` before the first HDF5 call, including `H5FD.is_ros3_available()`. All plugins must use the selected runtime.

See [using a private ROS3 build](../Docs/ADVANCED.md#using-a-private-ros3-build) for driver configuration and credential handling.
