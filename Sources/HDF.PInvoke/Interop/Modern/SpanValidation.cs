using System;

namespace HDF.PInvoke
{
    /// <summary>Checks managed buffer boundaries before passing span addresses to length-unaware native APIs.</summary>
    internal static unsafe class SpanValidation
    {
        /// <summary>Requires enough elements for an explicit native count, allowing null optional outputs.</summary>
        internal static void Capacity(int length, ulong required, string parameter, bool optional = false) =>
            BufferCapacity.Require(length, required, parameter, optional);

        /// <summary>Checks that a scalar managed value covers its native datatype representation.</summary>
        internal static bool Scalar<T>(long type, string parameter) where T : unmanaged
        {
            var size = H5T.get_size(type).ToInt64();
            if (size <= 0)
            {
                return false;
            }

            Capacity(sizeof(T), (ulong)size, parameter);

            return true;
        }

        /// <summary>Checks a packed buffer in bytes rather than assuming T matches the native datatype size.</summary>
        internal static bool Packed<T>(long type, ulong elements, int length, string parameter) where T : unmanaged
        {
            var size = H5T.get_size(type).ToInt64();
            if (size <= 0)
            {
                return false;
            }

            var available = checked((ulong)length * (ulong)sizeof(T));
            if (elements > available / (ulong)size)
            {
                throw new ArgumentException("The span does not cover the native datatype and element count.", parameter);
            }

            return true;
        }

        /// <summary>Checks storage through the selection bounding endpoint, including sparse selections and offsets.</summary>
        internal static bool Selection<T>(long type, long space, int length, string parameter) where T : unmanaged
        {
            var count = H5S.get_select_npoints(space);
            if (count < 0)
            {
                return false;
            }
            if (count == 0)
            {
                return true;
            }

            var rank = H5S.get_simple_extent_ndims(space);
            if (rank < 0)
            {
                return false;
            }

            var valid = H5S.select_valid(space);
            if (valid <= 0)
            {
                // A negative result already has a native diagnostic. Zero means the selection is invalid.
                if (valid == 0)
                {
                    ErrorScope.Fail("The selection extends outside its dataspace.");
                }

                return false;
            }

            if (rank == 0)
            {
                return Packed<T>(type, 1, length, parameter);
            }

            // HDF5 caps rank at 32; stack storage keeps the successful validation path allocation-free.
            if (rank > H5S.MAX_RANK)
            {
                return false;
            }

            ulong* dimensions = stackalloc ulong[rank];
            ulong* start = stackalloc ulong[rank];
            ulong* end = stackalloc ulong[rank];
            if (H5S.get_simple_extent_dims(space, dimensions, null) < 0 ||
                H5S.get_select_bounds_native(space, start, end) < 0)
            {
                return false;
            }

            ulong last = 0;
            for (var dimension = 0; dimension < rank; dimension++)
            {
                if (end[dimension] >= dimensions[dimension])
                {
                    ErrorScope.Fail("The selection extends outside its dataspace.");
                    return false;
                }

                last = checked(last * dimensions[dimension] + end[dimension]);
            }

            return Packed<T>(type, checked(last + 1), length, parameter);
        }

        /// <summary>Rejects missing transfer-list selections before HDF5 tries to copy a null dataspace.</summary>
        private static bool HasTransferSelection(long transfer)
        {
            if (transfer == H5P.DEFAULT)
            {
                ErrorScope.Fail("H5S.PLIST requires a dataset transfer list with a selection.");
                return false;
            }

            int valid = H5P.isa_class(transfer, H5P.DATASET_XFER);
            if (valid <= 0)
            {
                if (valid == 0)
                {
                    ErrorScope.Fail("H5S.PLIST requires a dataset transfer property list.");
                }

                return false;
            }

            // HDF5 2.3 stores a borrowed H5S_t pointer. Check its width and presence only, never its contents.
            const string property = "dset_io_selection";
            IntPtr size = IntPtr.Zero;
            if (H5P.get_size(transfer, property, ref size) < 0)
            {
                return false;
            }

            if (size != (IntPtr)IntPtr.Size)
            {
                ErrorScope.Fail("Unexpected HDF5 transfer selection property size.");
                return false;
            }

            IntPtr selection = IntPtr.Zero;
            if (H5P.get(transfer, property, (IntPtr)(&selection)) < 0)
            {
                return false;
            }

            if (selection == IntPtr.Zero)
            {
                ErrorScope.Fail("H5S.PLIST requires a selection on the dataset transfer list.");
                return false;
            }

            return true;
        }

        /// <summary>Checks an explicit memory selection, packed block or implicit file selection before dataset I/O.</summary>
        internal static bool Dataset<T>(long dataset, long type, long memorySpace, long fileSpace, long transfer, int length, string parameter) where T : unmanaged
        {
            if (memorySpace == H5S.PLIST || fileSpace == H5S.BLOCK)
            {
                ErrorScope.Fail("H5S.PLIST is only valid as a file dataspace and H5S.BLOCK only as a memory dataspace.");
                return false;
            }

            if (fileSpace == H5S.PLIST && !HasTransferSelection(transfer))
            {
                return false;
            }

            if (memorySpace != H5S.ALL && memorySpace != H5S.BLOCK)
            {
                return Selection<T>(type, memorySpace, length, parameter);
            }

            if (fileSpace != H5S.ALL && fileSpace != H5S.PLIST)
            {
                if (memorySpace == H5S.ALL)
                {
                    return Selection<T>(type, fileSpace, length, parameter);
                }

                var selected = H5S.get_select_npoints(fileSpace);

                return selected >= 0 && Packed<T>(type, (ulong)selected, length, parameter);
            }

            // HDF5 does not expose the DXPL selection. The full extent bounds every valid hyperslab.
            var space = H5D.get_space(dataset);
            if (space < 0)
            {
                return false;
            }

            return PackedSpace<T>(space, type, length, parameter);
        }

        /// <summary>Checks the packed extent of an attribute and releases its temporary dataspace.</summary>
        internal static bool Attribute<T>(long attribute, long type, int length, string parameter) where T : unmanaged
        {
            var space = H5A.get_space(attribute);
            if (space < 0)
            {
                return false;
            }

            return PackedSpace<T>(space, type, length, parameter);
        }

        /// <summary>Closes an owned space before validating the buffer so cleanup cannot erase a validation error.</summary>
        private static bool PackedSpace<T>(long space, long type, int length, string parameter) where T : unmanaged
        {
            long count = -1;
            try
            {
                count = H5S.get_simple_extent_npoints(space);
            }
            finally
            {
                using (count < 0 ? ErrorScope.Preserve() : default) H5S.close(space);
            }

            return count >= 0 && Packed<T>(type, (ulong)count, length, parameter);
        }

        /// <summary>Queries dataset rank without leaking the temporary dataspace identifier.</summary>
        internal static int DatasetRank(long dataset)
        {
            var space = H5D.get_space(dataset);
            if (space < 0)
            {
                return -1;
            }

            try
            {
                return H5S.get_simple_extent_ndims(space);
            }
            finally
            {
                using (ErrorScope.Preserve()) H5S.close(space);
            }
        }
    }
}
