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
using size_t = System.IntPtr;
using uint32_t = System.UInt32;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides high-level HDF5 dataset operations.
    /// </summary>
    public unsafe sealed partial class H5DO
    {
        /// <summary>Creates a stateless H5DO instance for compatibility. Call the API directly through <see cref="H5DO"/>.</summary>
        public H5DO() { }

        /// <summary>
        /// Initializes HDF5 before this API is first used.
        /// </summary>
        static H5DO()
        {
            H5.open();
        }

        /// <summary>
        /// Reads a raw data chunk directly from a dataset in a file into a buffer.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d_o.html
        /// </summary>
        /// <param name="dset_id">Identifier for the dataset to be read</param>
        /// <param name="dxpl_id">Transfer property list identifier for this
        /// I/O operation</param>
        /// <param name="filter_mask">Mask for identifying the filters used
        /// with the chunk</param>
        /// <param name="offset">Logical position of the chunk’s first element
        /// in the dataspace. Pass a reference to the first of at least rank contiguous coordinates; prefer the checked array overload.</param>
        /// <param name="buf">Buffer containing the chunk read from the dataset</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t read_chunk(hid_t dset_id, hid_t dxpl_id, ref hsize_t offset, ref uint32_t filter_mask, IntPtr buf) =>
            H5D.read_chunk(dset_id, dxpl_id, ref offset, ref filter_mask, buf);

        /// <summary>Transfers a raw chunk using one offset per dataset dimension.</summary>
        public static herr_t read_chunk(hid_t dset_id, hid_t dxpl_id, hsize_t[] offset, ref uint32_t filter_mask, IntPtr buf) =>
            H5D.read_chunk(dset_id, dxpl_id, offset, ref filter_mask, buf);

        /// <summary>
        /// Writes a raw data chunk from a buffer directly to a dataset.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d_o.html
        /// </summary>
        /// <param name="dset_id">Identifier for the dataset to write to</param>
        /// <param name="dxpl_id">UNUSED</param>
        /// <param name="filter_mask">Mask for identifying the filters in use</param>
        /// <param name="offset">Logical position of the chunk’s first element
        /// in the dataspace. Pass a reference to the first of at least rank contiguous coordinates; prefer the checked array overload.</param>
        /// <param name="data_size">Size of the actual data to be written in
        /// bytes</param>
        /// <param name="buf">Buffer containing data to be written to the file</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        public static herr_t write_chunk(hid_t dset_id, hid_t dxpl_id, uint32_t filter_mask, ref hsize_t offset, size_t data_size, IntPtr buf) =>
            H5D.write_chunk(dset_id, dxpl_id, filter_mask, ref offset, data_size, buf);

        /// <summary>Transfers a raw chunk using one offset per dataset dimension.</summary>
        public static herr_t write_chunk(hid_t dset_id, hid_t dxpl_id, uint32_t filter_mask, hsize_t[] offset, size_t data_size, IntPtr buf) =>
            H5D.write_chunk(dset_id, dxpl_id, filter_mask, offset, data_size, buf);

        /// <summary>
        /// Appends data to a dataset along a specified dimension.
        /// See https://support.hdfgroup.org/documentation/hdf5/latest/group___h5_d_o.html#ga1fcbd6fc898ccb603e85e75f9507a76c
        /// </summary>
        /// <param name="dset_id">Dataset identifier.</param>
        /// <param name="dxpl_id">Dataset transfer property list identifier.</param>
        /// <param name="axis">Dimension number (0-based).</param>
        /// <param name="num_elem">Number of elements to add along the
        /// dimension.</param>
        /// <param name="memtype">Memory type identifier.</param>
        /// <param name="buf">Data buffer.</param>
        /// <returns>Returns a non-negative value if successful; otherwise
        /// returns a negative value.</returns>
        [LibraryImport(Constants.HLDLLFileName, EntryPoint = "H5DOappend"), UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        public static partial herr_t append
            (hid_t dset_id, hid_t dxpl_id, uint axis, size_t num_elem, hid_t memtype, IntPtr buf);

    }
}
