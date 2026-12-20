# HDF.PInvoke add-ons

[HDF.PInvoke.Filters](HDF.PInvoke.Filters/README.md) adds Zstandard and LZF compression to the core HDF.PInvoke package. Deflate and SZIP are already built in. See the [filter guide](../Docs/FILTERS.md) for installation, read and write examples, deployment and troubleshooting.

For read-only S3 access, use the [ROS3 CMake options](HDF.PInvoke.ROS3/Native/HDF5Options.cmake) and follow [the private ROS3 build guide](../Docs/ADVANCED.md#using-a-private-ros3-build). The packaged runtime does not include ROS3.
