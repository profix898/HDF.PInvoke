if(WIN32)
  enable_language(RC)
endif()

# Add the binding adapter to the selected HDF5 core so it uses the same error stack.
function(hdf_pinvoke_sources)
  target_sources(${HDF5_LIBSH_TARGET} PRIVATE "${CMAKE_CURRENT_FUNCTION_LIST_DIR}/ErrorMessage.c")
  if(WIN32)
    foreach(target IN ITEMS ${HDF5_LIBSH_TARGET} ${HDF5_HL_LIBSH_TARGET})
      get_target_property(filename ${target} OUTPUT_NAME)
      configure_file("${CMAKE_CURRENT_FUNCTION_LIST_DIR}/Version.rc.in" "${target}.rc" @ONLY)
      target_sources(${target} PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/${target}.rc")
    endforeach()
  endif()
endfunction()

cmake_language(DEFER CALL hdf_pinvoke_sources)
