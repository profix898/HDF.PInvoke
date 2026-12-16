cmake_minimum_required(VERSION 3.26)
project(HDFPinvokeFilters LANGUAGES C CXX)
include(FetchContent)
if(NOT TARGET hdf5::hdf5)
  find_package(HDF5 2.3.0 EXACT CONFIG REQUIRED COMPONENTS C shared)
endif()

# Build the HDF Group's dynamic filter with its own static copy of Zstandard 1.5.7.
# Do not configure the other plugins or install anything into the HDF5 distribution.
FetchContent_Declare(hdf_plugins
  URL https://codeload.github.com/HDFGroup/hdf5_plugins/tar.gz/40932d3714e2e37ccef576fe57e068c6d50fe51d
  URL_HASH SHA256=3f38d00a2fb0eb85b7a1d5d3dfe8b1dcaa64cbe15fa05232e809a53d0d2cee94
  SOURCE_SUBDIR docs)
FetchContent_Declare(zstd
  URL https://codeload.github.com/facebook/zstd/tar.gz/f8745da6ff1ad1e7bab384bd1f9d742439278e99
  URL_HASH SHA256=4b0bd1f0cfb25e61b9103c35f27395530ff5b4c0d2513a00fd745849e85ea52c
  SOURCE_SUBDIR build/cmake)

set(CMAKE_POSITION_INDEPENDENT_CODE ON)
set(CMAKE_C_VISIBILITY_PRESET hidden)
set(ZSTD_LEGACY_SUPPORT OFF CACHE BOOL "" FORCE)
set(ZSTD_BUILD_SHARED OFF CACHE BOOL "" FORCE)
set(ZSTD_BUILD_STATIC ON CACHE BOOL "" FORCE)
set(ZSTD_BUILD_PROGRAMS OFF CACHE BOOL "" FORCE)
set(ZSTD_BUILD_TESTS OFF CACHE BOOL "" FORCE)
set(ZSTD_BUILD_CONTRIB OFF CACHE BOOL "" FORCE)
set(ZSTD_MULTITHREAD_SUPPORT OFF CACHE BOOL "" FORCE)
FetchContent_MakeAvailable(hdf_plugins zstd)

add_library(H5Zzstd MODULE "${hdf_plugins_SOURCE_DIR}/ZSTD/src/H5Zzstd.c")
target_link_libraries(H5Zzstd PRIVATE hdf5::hdf5 libzstd_static)

# musl resolves DT_NEEDED by name even when the core was loaded by absolute path.
# Resolve the plugin against the adjacent core without staging a second copy.
if(APPLE)
  set_target_properties(H5Zzstd PROPERTIES SUFFIX ".dylib")
  set(plugin_rpath "@loader_path")
elseif(UNIX)
  set(plugin_rpath "$ORIGIN")
endif()
set_target_properties(H5Zzstd PROPERTIES
  BUILD_WITH_INSTALL_RPATH YES INSTALL_RPATH "${plugin_rpath}"
  LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/plugin/$<CONFIG>")
