cmake_minimum_required(VERSION 3.26)
project(HDFPinvokeFilters LANGUAGES C)
include(FetchContent)
if(NOT TARGET hdf5::hdf5)
  find_package(HDF5 2.3.0 EXACT CONFIG REQUIRED COMPONENTS C shared)
endif()

# Use the same immutable archives for every RID and the release inventory.
file(READ "${CMAKE_CURRENT_SOURCE_DIR}/sources.json" sources)
string(JSON count LENGTH "${sources}")
math(EXPR last "${count} - 1")
foreach(i RANGE ${last})
  foreach(key id url sha256)
    string(JSON ${key} GET "${sources}" ${i} ${key})
  endforeach()
  # Only populate the source tree. Build the selected codecs below.
  FetchContent_Declare(${id} URL "${url}" URL_HASH "SHA256=${sha256}" SOURCE_SUBDIR __source_only__)
  FetchContent_MakeAvailable(${id})
endforeach()

set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${CMAKE_CURRENT_SOURCE_DIR}/sources.json")
include(Notices.cmake)

set(CMAKE_POSITION_INDEPENDENT_CODE ON)
set(CMAKE_C_VISIBILITY_PRESET hidden)
set(CMAKE_C_STANDARD 11)
if(MSVC)
  add_compile_definitions(_CRT_SECURE_NO_WARNINGS)
endif()

# Compile each dependency once. Each plugin links its own static copy.
foreach(option LEGACY_SUPPORT BUILD_SHARED BUILD_PROGRAMS BUILD_TESTS BUILD_CONTRIB MULTITHREAD_SUPPORT)
  set(ZSTD_${option} OFF CACHE BOOL "" FORCE)
endforeach()
set(ZSTD_BUILD_STATIC ON CACHE BOOL "" FORCE)
add_subdirectory("${zstd_SOURCE_DIR}/build/cmake" zstd EXCLUDE_FROM_ALL)

add_library(codec_lzf STATIC "${lzf_SOURCE_DIR}/lzf/lzf/lzf_c.c" "${lzf_SOURCE_DIR}/lzf/lzf/lzf_d.c")
target_include_directories(codec_lzf PUBLIC "${lzf_SOURCE_DIR}/lzf/lzf")

# Keep plugin names identical across CMake generators, including multi-config Windows builds.
function(filter name)
  add_library(H5Z${name} MODULE ${ARGN})
  target_link_libraries(H5Z${name} PRIVATE hdf5::hdf5)
  if(APPLE)
    set_target_properties(H5Z${name} PROPERTIES SUFFIX ".dylib")
    set(plugin_rpath "@loader_path")
  elseif(UNIX)
    set(plugin_rpath "$ORIGIN")
  endif()
  set_target_properties(H5Z${name} PROPERTIES
    BUILD_WITH_INSTALL_RPATH YES INSTALL_RPATH "${plugin_rpath}"
    LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/plugin/$<CONFIG>")
endfunction()

# Supply the standard header probes used by the HDF Group adapters.
set(filters zstd lzf)
foreach(codec IN LISTS filters)
  string(TOUPPER "${codec}" folder)
  file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/${codec}_config.h"
    "#include <stdint.h>\n#include <stdlib.h>\n#include <string.h>\n#include <errno.h>\n")
  set(adapter "${hdf_plugins_SOURCE_DIR}/${folder}/src")
  filter(${codec} "${adapter}/H5Z${codec}.c")
  target_include_directories(H5Z${codec} PRIVATE "${CMAKE_CURRENT_BINARY_DIR}")
endforeach()
target_link_libraries(H5Zzstd PRIVATE libzstd_static)
target_link_libraries(H5Zlzf PRIVATE codec_lzf)

# Read reference files from the pinned HDF Group archive without rewriting them.
add_executable(filter_examples examples.c)
target_link_libraries(filter_examples PRIVATE hdf5::hdf5)
if(WIN32)
  add_custom_command(TARGET filter_examples POST_BUILD
    COMMAND "${CMAKE_COMMAND}" -E copy_if_different "$<TARGET_FILE:hdf5::hdf5>" "$<TARGET_FILE_DIR:filter_examples>" VERBATIM)
endif()
foreach(codec IN LISTS filters)
  string(TOUPPER "${codec}" folder)
  set(example "${hdf_plugins_SOURCE_DIR}/${folder}/example/testfiles/h5ex_d_${codec}.h5")
  add_test(NAME "example_${codec}" COMMAND filter_examples "${codec}" "${example}")
  set_tests_properties("example_${codec}" PROPERTIES ENVIRONMENT "HDF5_PLUGIN_PATH=$<TARGET_FILE_DIR:H5Z${codec}>")
endforeach()
