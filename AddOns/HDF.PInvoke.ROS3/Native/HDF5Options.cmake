# Initial cache for an isolated ROS3-enabled build of the same upstream HDF5 sources.
# Supply the AWS CRT dependencies separately and use a dedicated build and install prefix.
include("${CMAKE_CURRENT_LIST_DIR}/../../../Native/HDF5Options.cmake")
set(HDF5_ENABLE_ROS3_VFD ON CACHE BOOL "Enable the read-only S3 virtual file driver" FORCE)
