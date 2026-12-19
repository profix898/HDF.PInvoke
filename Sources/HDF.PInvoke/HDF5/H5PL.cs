/* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
 * Copyright by The HDF Group.                                               *
 * Copyright by the Board of Trustees of the University of Illinois.         *
 * All rights reserved.                                                      *
 *                                                                           *
 * This file is part of HDF.PInvoke. Copyright notices and redistribution
 * terms for the wrapper and its native dependencies are in LICENSE.txt
 * at the repository and package root.
 * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * */

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

using herr_t = System.Int32;
using ssize_t = System.IntPtr;
using uint32_t = System.UInt32;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides configuration of the native HDF5 plugin search path and loading policy.
    /// </summary>
    public unsafe sealed partial class H5PL
    {
        /// <summary>Creates a stateless H5PL instance for compatibility. Call the API directly through <see cref="H5PL"/>.</summary>
        public H5PL() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5PL()
        {
            H5.open();
        }

        /// <summary>
        /// Identifies the category of a dynamically loaded HDF5 plugin.
        /// </summary>
        public enum type_t
        {
            /// <summary>
            /// Error.
            /// </summary>
            TYPE_ERROR = -1,

            /// <summary>
            /// Filter.
            /// </summary>
            TYPE_FILTER = 0,

            /// <summary>
            /// VOL connector.
            /// </summary>
            TYPE_VOL = 1,

            /// <summary>
            /// Virtual file driver.
            /// </summary>
            TYPE_VFD = 2,

            /// <summary>
            /// Sentinel: This must be last!.
            /// </summary>
            TYPE_NONE = 3
        };

        /// <summary>
        /// The plugin-loading mask bit that permits filter plugins.
        /// </summary>
        public const int FILTER_PLUGIN = 0x0001;

        /// <summary>
        /// The plugin-loading mask bit that permits VOL connector plugins.
        /// </summary>
        public const int VOL_PLUGIN = 0x0002;

        /// <summary>
        /// The plugin-loading mask bit that permits virtual file driver plugins.
        /// </summary>
        public const int VFD_PLUGIN = 0x0004;

        /// <summary>
        /// The plugin-loading mask that permits all plugin categories.
        /// </summary>
        public const int ALL_PLUGIN = 0xffff;

        /// <summary>
        /// Append a plugin path to the plugin search path.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#gac74200fdc02f794f3fae753fe8b850b0
        /// </summary>
        /// <param name="plugin_path">The plugin path</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLappend", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t append(string plugin_path);

        /// <summary>
        /// Query the plugin path at the specified index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html
        /// </summary>
        /// <param name="index">Index</param>
        /// <param name="pathname">Path name</param>
        /// <param name="size">Buffer size (in bytes)</param>
        /// <returns>Returns the length of the path, a non-negative value if
        /// successful; otherwise returns a negative value.</returns>
        public static ssize_t get(uint32_t index,
            StringBuilder? pathname, IntPtr size)
        {
            using (var scratch = Utf8Buffer.Rent(pathname, size))
            {
                fixed (byte* buffer = scratch.Buffer)
                {
                    var result = get_utf8(index, buffer, size);

                    if (result.ToInt64() >= 0)
                    {
                        Utf8Buffer.CopyTo(buffer, scratch.Capacity, pathname);
                    }

                    return result;
                }
            }
        }

        /// <summary>
        /// Invokes the native <c>H5PLget</c> entry point using its explicit ABI declaration.
        /// </summary>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLget"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial ssize_t get_utf8(uint32_t index, byte* buffer, IntPtr size);

        /// <summary>
        /// Query state of the loading of dynamic plugins.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#gadde42938cf1cc41fa392e8719050b52a
        /// </summary>
        /// <param name="plugin_flags">List of dynamic plugin types that are
        /// enabled or disabled.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLget_loading_state"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_loading_state(ref int plugin_flags);

        /// <summary>
        /// Insert a plugin path at the specified index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#gacc5153b0db6b3f876c3980bf34f931fc
        /// </summary>
        /// <param name="plugin_path">The plugin path</param>
        /// <param name="index">Index</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLinsert", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t insert(string plugin_path, uint32_t index);

        /// <summary>
        /// Insert a plugin path at the beginning of the list.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#ga1f2300ef2de6e430af330de7d194576f
        /// </summary>
        /// <param name="plugin_path">The plugin path</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLprepend", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t prepend(string plugin_path);

        /// <summary>
        /// Remove the plugin path at the specified index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#gaa566196b7c6970c255feac4cf9f3bf40
        /// </summary>
        /// <param name="index">Index</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLremove"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t remove(uint32_t index);

        /// <summary>
        /// Replace the plugin path at the specified index.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#gab0f8d4e8d0b81cb55cf8b9de5095dc0b
        /// </summary>
        /// <param name="plugin_path">The plugin path</param>
        /// <param name="index">Index</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLreplace", StringMarshalling = StringMarshalling.Utf8), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t replace(string plugin_path, uint32_t index);

        /// <summary>
        /// Control the loading of dynamic plugins.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#ga3ee7276ca1168b175661db3866f8db0e
        /// </summary>
        /// <param name="plugin_flags">The list of dynamic plugin types to
        /// enable or disable.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLset_loading_state"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t set_loading_state(int plugin_flags);

        /// <summary>
        /// Query the size of the current list of plugin paths.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_p_l.html#ga30b799ad7e9645312ef8975a610b4b18
        /// </summary>
        /// <param name="listsize">The size of the current list of plugin
        /// paths.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5PLsize"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t size(ref uint32_t listsize);
    }
}
