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
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using htri_t = System.Int32;
using size_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides native HDF5 data-filter registration and capability queries.
    /// </summary>
    public unsafe sealed partial class H5Z
    {
        /// <summary>Creates a stateless H5Z instance for compatibility. Call the API directly through <see cref="H5Z"/>.</summary>
        public H5Z() { }

        /// <summary>Native <c>H5Z_FILTER_ALL</c> value.</summary>
        public const filter_t FILTER_ALL = filter_t.NONE;

        /// <summary>Native <c>H5Z_MAX_NFILTERS</c> value.</summary>
        public const uint MAX_NFILTERS = 32;

        /// <summary>Native <c>H5Z_FLAG_DEFMASK</c> value.</summary>
        public const uint FLAG_DEFMASK = 0x00ff;

        /// <summary>Native <c>H5Z_FLAG_MANDATORY</c> value.</summary>
        public const uint FLAG_MANDATORY = 0x0000;

        /// <summary>Native <c>H5Z_FLAG_OPTIONAL</c> value.</summary>
        public const uint FLAG_OPTIONAL = 0x0001;

        /// <summary>Native <c>H5Z_FLAG_INVMASK</c> value.</summary>
        public const uint FLAG_INVMASK = 0xff00;

        /// <summary>Native <c>H5Z_FLAG_REVERSE</c> value.</summary>
        public const uint FLAG_REVERSE = 0x0100;

        /// <summary>Native <c>H5Z_FLAG_SKIP_EDC</c> value.</summary>
        public const uint FLAG_SKIP_EDC = 0x0200;

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5Z()
        {
            H5.open();
        }

        /// <summary>
        /// Filter IDs
        /// </summary>
        public enum filter_t
        {
            /// <summary>
            /// no filter [value = -1]
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// reserved indefinitely [value = 0]
            /// </summary>
            NONE = 0,

            /// <summary>
            /// deflation like gzip ]value = 1]
            /// </summary>
            DEFLATE = 1,

            /// <summary>
            /// shuffle the data [value = 2]
            /// </summary>
            SHUFFLE = 2,

            /// <summary>
            /// fletcher32 checksum of EDC [value = 3]
            /// </summary>
            FLETCHER32 = 3,

            /// <summary>
            /// szip compression [value = 4]
            /// </summary>
            SZIP = 4,

            /// <summary>
            /// nbit compression [value = 5]
            /// </summary>
            NBIT = 5,

            /// <summary>
            /// scale+offset compression [value = 6]
            /// </summary>
            SCALEOFFSET = 6,

            /// <summary>
            /// filter ids below this value are reserved for library use [value = 256]
            /// </summary>
            RESERVED = 256,

            /// <summary>LZF filter ID. Requires a compatible external plugin.</summary>
            LZF = 32000,

            /// <summary>Blosc filter ID. Requires a compatible external plugin.</summary>
            BLOSC = 32001,

            /// <summary>LZ4 filter ID. Requires a compatible external plugin.</summary>
            LZ4 = 32004,

            /// <summary>Bitshuffle filter ID. Requires a compatible external plugin.</summary>
            BITSHUFFLE = 32008,

            /// <summary>ZFP filter ID. Requires a compatible external plugin.</summary>
            ZFP = 32013,

            /// <summary>Zstandard filter ID. Requires a compatible external plugin.</summary>
            ZSTD = 32015,

            /// <summary>SZ filter ID. Requires a compatible external plugin.</summary>
            SZ = 32017,

            /// <summary>Blosc2 filter ID. Requires a compatible external plugin.</summary>
            BLOSC2 = 32026,

            /// <summary>
            /// maximum filter id [value = 65535]
            /// </summary>
            MAX = 65535
        }

        /// <summary>
        /// Special parameters for ScaleOffset filter
        /// </summary>
        public enum SO_scale_type_t
        {
            /// <summary>
            /// Uses decimal scaling for floating-point scale-offset compression.
            /// </summary>
            FLOAT_DSCALE = 0,

            /// <summary>
            /// Selects floating-point exponent scaling; support depends on the native scale-offset filter.
            /// </summary>
            FLOAT_ESCALE = 1,

            /// <summary>
            /// Uses integer scale-offset compression.
            /// </summary>
            INT = 2
        }

        /// <summary>
        /// Values to decide if EDC is enabled for reading data
        /// </summary>
        public enum EDC_t
        {
            /// <summary>
            /// error value
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// Disables error-detection checks during dataset reads.
            /// </summary>
            DISABLE = 0,

            /// <summary>
            /// Enables error-detection checks during dataset reads.
            /// </summary>
            ENABLE = 1,

            /// <summary>
            /// Indicates that no error-detection policy is specified.
            /// </summary>
            NO = 2
        }

        /// <summary>
        /// Legacy version value for filter registrations without feature flags.
        /// </summary>
        public const int CLASS_T_VERS = 1;

        /// <summary>Identifies the original filter layout without feature flags.</summary>
        public const int CLASS_T_VERS_2 = 2;

        /// <summary>Identifies the filter layout with a 64-bit feature mask.</summary>
        public const int CLASS_T_VERS_3 = 3;

        /// <summary>The filter callback can execute concurrently on multiple threads.</summary>
        public const ulong FEAT_FILTER_THREADSAFE = 1;

        /// <summary>The filter only uses HDF5 allocation and error-reporting functions permitted during threaded I/O.</summary>
        public const ulong FEAT_FILTER_NO_H5_CALLS = 2;

        /// <summary>Selects entropy coding for <see cref="H5P.set_szip"/>.</summary>
        public const uint SZIP_EC_OPTION_MASK = 4;

        /// <summary>Selects nearest-neighbor coding for <see cref="H5P.set_szip"/>.</summary>
        public const uint SZIP_NN_OPTION_MASK = 32;

        /// <summary>Maximum even number of pixels per SZIP block.</summary>
        public const uint SZIP_MAX_PIXELS_PER_BLOCK = 32;

        /// <summary>
        /// Reports that the filter supports encoding data.
        /// </summary>
        public const uint CONFIG_ENCODE_ENABLED = 0x0001u;

        /// <summary>
        /// Reports that the filter supports decoding data.
        /// </summary>
        public const uint CONFIG_DECODE_ENABLED = 0x0002u;

        /// <summary>
        /// Return values for filter callback function
        /// </summary>
        public enum cb_return_t
        {
            /// <summary>
            /// Reports an error from the filter-failure callback.
            /// </summary>
            ERROR = -1,

            /// <summary>
            /// I/O should fail if filter fails.
            /// </summary>
            FAIL = 0,

            /// <summary>
            /// I/O continues if filter fails.
            /// </summary>
            CONT = 1,

            /// <summary>
            /// The callback-result sentinel; it is not a usable callback result.
            /// </summary>
            NO = 2
        }

        /// <summary>
        /// Filter callback function definition
        /// </summary>
        /// <param name="filter">The identifier of the filter that failed.</param>
        /// <param name="buf">The native data buffer.</param>
        /// <param name="buf_size">The buffer capacity in bytes.</param>
        /// <param name="op_data">The caller-provided callback state.</param>
        /// <returns>CONT to continue I/O despite the filter failure, or FAIL to fail I/O.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate cb_return_t filter_func_t
        (filter_t filter, IntPtr buf, size_t buf_size, IntPtr op_data);

        /// <summary>
        /// Determines whether a filter can be applied to a dataset&apos;s datatype and creation properties.
        /// </summary>
        /// <param name="dcpl_id">The dataset-creation property-list identifier.</param>
        /// <param name="type_id">The dataset datatype identifier.</param>
        /// <param name="space_id">The dataset dataspace identifier.</param>
        /// <returns>A positive value if applicable, zero if not applicable, or a negative value on error.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate htri_t can_apply_func_t
        (hid_t dcpl_id, hid_t type_id, hid_t space_id);

        /// <summary>
        /// Updates a filter&apos;s local parameters for a dataset before data is written.
        /// </summary>
        /// <param name="dcpl_id">The dataset-creation property-list identifier.</param>
        /// <param name="type_id">The dataset datatype identifier.</param>
        /// <param name="space_id">The dataset dataspace identifier.</param>
        /// <returns>A nonnegative value on success, or a negative value on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate herr_t set_local_func_t
        (hid_t dcpl_id, hid_t type_id, hid_t space_id);

        /// <summary>
        /// Transforms a chunk buffer while applying or reversing a dataset filter.
        /// </summary>
        /// <param name="flags">The native flags controlling the filter operation, including reverse filtering when decoding.</param>
        /// <param name="cd_nelmts">The number of filter client-data values.</param>
        /// <param name="cd_values">Pointer to cd_nelmts unsigned 32-bit client-data values. Read only during the callback.</param>
        /// <param name="nbytes">The number of valid bytes in the input buffer.</param>
        /// <param name="buf_size">Address of the native <c>size_t</c> buffer capacity (<c>size_t*</c>); update if reallocating.</param>
        /// <param name="buf">Address of the native data buffer pointer (<c>void**</c>); read via <c>Marshal.ReadIntPtr</c> or pointer dereference.</param>
        /// <returns>The number of valid bytes in the transformed buffer, or zero on failure.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate size_t func_t
        (uint flags, size_t cd_nelmts, IntPtr cd_values, size_t nbytes,
                 IntPtr buf_size, IntPtr buf);

        /// <summary>
        /// The filter table maps filter identification numbers to structs that
        /// contain a pointers to the filter function and timing statistics.
        /// </summary>
        public struct class_t
        {
            /// <summary>
            /// Version number of the <code>class_t</code> struct
            /// </summary>
            public int version;

            /// <summary>
            /// Filter ID number
            /// </summary>
            public filter_t id;

            /// <summary>
            /// Does this filter have an encoder?
            /// </summary>
            public uint encoder_present;

            /// <summary>
            /// Does this filter have a decoder?
            /// </summary>
            public uint decoder_present;

            /// <summary>
            /// Filter name for debugging and inspection, encoded as UTF-8 on registration.
            /// </summary>
            public string? name;

            /// <summary>
            /// The "can apply" callback for a filter
            /// </summary>
            public can_apply_func_t? can_apply;

            /// <summary>
            /// The "set local" callback for a filter
            /// </summary>
            public set_local_func_t? set_local;

            /// <summary>
            /// The actual filter function
            /// </summary>
            public func_t filter;

            /// <summary>Filter capabilities declared to HDF5 with <see cref="CLASS_T_VERS_3"/>. Leave zero for older layouts.</summary>
            public ulong feature_flags;
        }

        /// <summary>
        /// Determines whether a filter is available.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_z.html#ga3594e10d70739ccda55ebb55b17b50ee
        /// </summary>
        /// <param name="filter">Filter identifier.</param>
        /// <returns>Returns a Boolean value if successful;
        /// otherwise returns a negative value.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Zfilter_avail"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial htri_t filter_avail(filter_t filter);

        /// <summary>
        /// Retrieves information about a filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_z.html#ga9ef800ceec249c8819492545def9adba
        /// </summary>
        /// <param name="filter">Identifier of the filter to query.</param>
        /// <param name="filter_config">A bit field encoding the returned
        /// filter information</param>
        /// <returns>Returns a non-negative value on success, a negative value
        /// on failure.</returns>
        [LibraryImport(Constants.DLLFileName, EntryPoint = "H5Zget_filter_info"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t get_filter_info
            (filter_t filter, ref uint filter_config);

        /// <summary>Registers a managed filter and retains its callbacks until replacement, unregistration or shutdown.</summary>
        /// <param name="filter_class">The managed filter definition, including its identifier and transform callback.</param>
        /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
        public static herr_t register(ref class_t filter_class) => FilterClassRegistry.Register(ref filter_class);

        /// <summary>Registers a native filter descriptor returned by a trusted HDF5 filter plugin.</summary>
        /// <param name="filter_class">Pointer to a valid, versioned H5Z_class2_t or H5Z_class3_t descriptor.</param>
        /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
        /// <remarks>
        /// Verify the plugin type before passing the result of H5PLget_plugin_info. HDF5 borrows the name
        /// and callbacks. Keep the module loaded until successful unregistration or HDF5 shutdown.
        /// Registration replaces any previous filter with the same ID. Invalid pointers can crash the process.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The descriptor pointer is null.</exception>
        /// <exception cref="ArgumentException">The descriptor does not use a supported layout.</exception>
        public static herr_t register(IntPtr filter_class) => FilterClassRegistry.Register(filter_class);

        /// <summary>
        /// Unregisters a filter.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_z.html
        /// </summary>
        /// <param name="filter">Identifier of the filter to be unregistered.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t unregister(filter_t filter) => FilterClassRegistry.Unregister(filter);
    }
}
