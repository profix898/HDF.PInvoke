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
using System.Runtime.InteropServices;
using System.Text;
using hbool_t = System.Byte;
using herr_t = System.Int32;
using hid_t = System.Int64;
using hsize_t = System.UInt64;
using htri_t = System.Int32;
using size_t = System.IntPtr;

namespace HDF.PInvoke
{
    /// <summary>
    /// Provides HDF5 error-stack operations and predefined error identifiers.
    /// </summary>
    public unsafe sealed partial class H5E
    {
        /// <summary>
        /// Extensible Array.
        /// </summary>
        public static hid_t EARRAY => H5DLLImporter.Instance.GetCurrentHid("H5E_EARRAY_g");

        /// <summary>
        /// Fixed Array.
        /// </summary>
        public static hid_t FARRAY => H5DLLImporter.Instance.GetCurrentHid("H5E_FARRAY_g");

        /// <summary>
        /// Unable to create a flush dependency.
        /// </summary>
        public static hid_t CANTDEPEND => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTDEPEND_g");

        /// <summary>
        /// Unable to destroy a flush dependency.
        /// </summary>
        public static hid_t CANTUNDEPEND => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNDEPEND_g");

        /// <summary>
        /// Unable to notify object about action.
        /// </summary>
        public static hid_t CANTNOTIFY => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTNOTIFY_g");

        /// <summary>
        /// Unable to cork an object.
        /// </summary>
        public static hid_t CANTCORK => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCORK_g");

        /// <summary>
        /// Unable to uncork an object.
        /// </summary>
        public static hid_t CANTUNCORK => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNCORK_g");

        /// <summary>
        /// Can&apos;t append object.
        /// </summary>
        public static hid_t CANTAPPEND => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTAPPEND_g");

        /// <summary>
        /// The predefined HDF5 error-class identifier, owned by the native library.
        /// </summary>
        public static hid_t ERR_CLS => H5DLLImporter.Instance.GetCurrentHid("H5E_ERR_CLS_g");

        /// <summary>
        /// Dataset.
        /// </summary>
        public static hid_t DATASET => H5DLLImporter.Instance.GetCurrentHid("H5E_DATASET_g");

        /// <summary>
        /// Function entry/exit.
        /// </summary>
        public static hid_t FUNC => H5DLLImporter.Instance.GetCurrentHid("H5E_FUNC_g");

        /// <summary>
        /// Data storage.
        /// </summary>
        public static hid_t STORAGE => H5DLLImporter.Instance.GetCurrentHid("H5E_STORAGE_g");

        /// <summary>
        /// File accessibility.
        /// </summary>
        public static hid_t FILE => H5DLLImporter.Instance.GetCurrentHid("H5E_FILE_g");

        /// <summary>
        /// Shared Object Header Messages.
        /// </summary>
        public static hid_t SOHM => H5DLLImporter.Instance.GetCurrentHid("H5E_SOHM_g");

        /// <summary>
        /// Symbol table.
        /// </summary>
        public static hid_t SYM => H5DLLImporter.Instance.GetCurrentHid("H5E_SYM_g");

        /// <summary>
        /// Plugin for dynamically loaded library.
        /// </summary>
        public static hid_t PLUGIN => H5DLLImporter.Instance.GetCurrentHid("H5E_PLUGIN_g");

        /// <summary>
        /// Virtual File Layer.
        /// </summary>
        public static hid_t VFL => H5DLLImporter.Instance.GetCurrentHid("H5E_VFL_g");

        /// <summary>
        /// Internal error (too specific to document in detail).
        /// </summary>
        public static hid_t INTERNAL => H5DLLImporter.Instance.GetCurrentHid("H5E_INTERNAL_g");

        /// <summary>
        /// B-Tree node.
        /// </summary>
        public static hid_t BTREE => H5DLLImporter.Instance.GetCurrentHid("H5E_BTREE_g");

        /// <summary>
        /// References.
        /// </summary>
        public static hid_t REFERENCE => H5DLLImporter.Instance.GetCurrentHid("H5E_REFERENCE_g");

        /// <summary>
        /// Dataspace.
        /// </summary>
        public static hid_t DATASPACE => H5DLLImporter.Instance.GetCurrentHid("H5E_DATASPACE_g");

        /// <summary>
        /// Resource unavailable.
        /// </summary>
        public static hid_t RESOURCE => H5DLLImporter.Instance.GetCurrentHid("H5E_RESOURCE_g");

        /// <summary>
        /// Property lists.
        /// </summary>
        public static hid_t PLIST => H5DLLImporter.Instance.GetCurrentHid("H5E_PLIST_g");

        /// <summary>
        /// Links.
        /// </summary>
        public static hid_t LINK => H5DLLImporter.Instance.GetCurrentHid("H5E_LINK_g");

        /// <summary>
        /// Datatype.
        /// </summary>
        public static hid_t DATATYPE => H5DLLImporter.Instance.GetCurrentHid("H5E_DATATYPE_g");

        /// <summary>
        /// Reference Counted Strings.
        /// </summary>
        public static hid_t RS => H5DLLImporter.Instance.GetCurrentHid("H5E_RS_g");

        /// <summary>
        /// Heap.
        /// </summary>
        public static hid_t HEAP => H5DLLImporter.Instance.GetCurrentHid("H5E_HEAP_g");

        /// <summary>
        /// Object header.
        /// </summary>
        public static hid_t OHDR => H5DLLImporter.Instance.GetCurrentHid("H5E_OHDR_g");

        /// <summary>
        /// Attribute.
        /// </summary>
        public static hid_t ATTR => H5DLLImporter.Instance.GetCurrentHid("H5E_ATTR_g");

        /// <summary>
        /// No error.
        /// </summary>
        public static hid_t NONE_MAJOR => H5DLLImporter.Instance.GetCurrentHid("H5E_NONE_MAJOR_g");

        /// <summary>
        /// Low-level I/O.
        /// </summary>
        public static hid_t IO => H5DLLImporter.Instance.GetCurrentHid("H5E_IO_g");

        /// <summary>
        /// Skip Lists.
        /// </summary>
        public static hid_t SLIST => H5DLLImporter.Instance.GetCurrentHid("H5E_SLIST_g");

        /// <summary>
        /// External file list.
        /// </summary>
        public static hid_t EFL => H5DLLImporter.Instance.GetCurrentHid("H5E_EFL_g");

        /// <summary>
        /// Ternary Search Trees.
        /// </summary>
        public static hid_t TST => H5DLLImporter.Instance.GetCurrentHid("H5E_TST_g");

        /// <summary>
        /// Invalid arguments to routine.
        /// </summary>
        public static hid_t ARGS => H5DLLImporter.Instance.GetCurrentHid("H5E_ARGS_g");

        /// <summary>
        /// Error API.
        /// </summary>
        public static hid_t ERROR => H5DLLImporter.Instance.GetCurrentHid("H5E_ERROR_g");

        /// <summary>
        /// Data filters.
        /// </summary>
        public static hid_t PLINE => H5DLLImporter.Instance.GetCurrentHid("H5E_PLINE_g");

        /// <summary>
        /// Free Space Manager.
        /// </summary>
        public static hid_t FSPACE => H5DLLImporter.Instance.GetCurrentHid("H5E_FSPACE_g");

        /// <summary>
        /// Object cache.
        /// </summary>
        public static hid_t CACHE => H5DLLImporter.Instance.GetCurrentHid("H5E_CACHE_g");

        /// <summary>
        /// Seek failed.
        /// </summary>
        public static hid_t SEEKERROR => H5DLLImporter.Instance.GetCurrentHid("H5E_SEEKERROR_g");

        /// <summary>
        /// Read failed.
        /// </summary>
        public static hid_t READERROR => H5DLLImporter.Instance.GetCurrentHid("H5E_READERROR_g");

        /// <summary>
        /// Write failed.
        /// </summary>
        public static hid_t WRITEERROR => H5DLLImporter.Instance.GetCurrentHid("H5E_WRITEERROR_g");

        /// <summary>
        /// Close failed.
        /// </summary>
        public static hid_t CLOSEERROR => H5DLLImporter.Instance.GetCurrentHid("H5E_CLOSEERROR_g");

        /// <summary>
        /// Address overflowed.
        /// </summary>
        public static hid_t OVERFLOW => H5DLLImporter.Instance.GetCurrentHid("H5E_OVERFLOW_g");

        /// <summary>
        /// File control (fcntl) failed.
        /// </summary>
        public static hid_t FCNTL => H5DLLImporter.Instance.GetCurrentHid("H5E_FCNTL_g");

        /// <summary>
        /// No space available for allocation.
        /// </summary>
        public static hid_t NOSPACE => H5DLLImporter.Instance.GetCurrentHid("H5E_NOSPACE_g");

        /// <summary>
        /// Can&apos;t allocate space.
        /// </summary>
        public static hid_t CANTALLOC => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTALLOC_g");

        /// <summary>
        /// Unable to copy object.
        /// </summary>
        public static hid_t CANTCOPY => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCOPY_g");

        /// <summary>
        /// Unable to free object.
        /// </summary>
        public static hid_t CANTFREE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTFREE_g");

        /// <summary>
        /// Object already exists.
        /// </summary>
        public static hid_t ALREADYEXISTS => H5DLLImporter.Instance.GetCurrentHid("H5E_ALREADYEXISTS_g");

        /// <summary>
        /// Unable to lock object.
        /// </summary>
        public static hid_t CANTLOCK => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTLOCK_g");

        /// <summary>
        /// Unable to unlock object.
        /// </summary>
        public static hid_t CANTUNLOCK => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNLOCK_g");

        /// <summary>
        /// Unable to garbage collect.
        /// </summary>
        public static hid_t CANTGC => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTGC_g");

        /// <summary>
        /// Unable to compute size.
        /// </summary>
        public static hid_t CANTGETSIZE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTGETSIZE_g");

        /// <summary>
        /// Object is already open.
        /// </summary>
        public static hid_t OBJOPEN => H5DLLImporter.Instance.GetCurrentHid("H5E_OBJOPEN_g");

        /// <summary>
        /// Can&apos;t restore condition.
        /// </summary>
        public static hid_t CANTRESTORE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTRESTORE_g");

        /// <summary>
        /// Can&apos;t compute value.
        /// </summary>
        public static hid_t CANTCOMPUTE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCOMPUTE_g");

        /// <summary>
        /// Can&apos;t extend heap&apos;s space.
        /// </summary>
        public static hid_t CANTEXTEND => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTEXTEND_g");

        /// <summary>
        /// Can&apos;t attach object.
        /// </summary>
        public static hid_t CANTATTACH => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTATTACH_g");

        /// <summary>
        /// Can&apos;t update object.
        /// </summary>
        public static hid_t CANTUPDATE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUPDATE_g");

        /// <summary>
        /// Can&apos;t operate on object.
        /// </summary>
        public static hid_t CANTOPERATE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTOPERATE_g");

        /// <summary>
        /// Unable to initialize object.
        /// </summary>
        public static hid_t CANTINIT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTINIT_g");

        /// <summary>
        /// Object already initialized.
        /// </summary>
        public static hid_t ALREADYINIT => H5DLLImporter.Instance.GetCurrentHid("H5E_ALREADYINIT_g");

        /// <summary>
        /// Unable to release object.
        /// </summary>
        public static hid_t CANTRELEASE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTRELEASE_g");

        /// <summary>
        /// Can&apos;t get value.
        /// </summary>
        public static hid_t CANTGET => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTGET_g");

        /// <summary>
        /// Can&apos;t set value.
        /// </summary>
        public static hid_t CANTSET => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSET_g");

        /// <summary>
        /// Duplicate class name in parent class.
        /// </summary>
        public static hid_t DUPCLASS => H5DLLImporter.Instance.GetCurrentHid("H5E_DUPCLASS_g");

        /// <summary>
        /// Disallowed operation.
        /// </summary>
        public static hid_t SETDISALLOWED => H5DLLImporter.Instance.GetCurrentHid("H5E_SETDISALLOWED_g");

        /// <summary>
        /// Can&apos;t merge objects.
        /// </summary>
        public static hid_t CANTMERGE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMERGE_g");

        /// <summary>
        /// Can&apos;t revive object.
        /// </summary>
        public static hid_t CANTREVIVE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTREVIVE_g");

        /// <summary>
        /// Can&apos;t shrink container.
        /// </summary>
        public static hid_t CANTSHRINK => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSHRINK_g");

        /// <summary>
        /// Bad object header link count.
        /// </summary>
        public static hid_t LINKCOUNT => H5DLLImporter.Instance.GetCurrentHid("H5E_LINKCOUNT_g");

        /// <summary>
        /// Wrong version number.
        /// </summary>
        public static hid_t VERSION => H5DLLImporter.Instance.GetCurrentHid("H5E_VERSION_g");

        /// <summary>
        /// Alignment error.
        /// </summary>
        public static hid_t ALIGNMENT => H5DLLImporter.Instance.GetCurrentHid("H5E_ALIGNMENT_g");

        /// <summary>
        /// Unrecognized message.
        /// </summary>
        public static hid_t BADMESG => H5DLLImporter.Instance.GetCurrentHid("H5E_BADMESG_g");

        /// <summary>
        /// Can&apos;t delete message.
        /// </summary>
        public static hid_t CANTDELETE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTDELETE_g");

        /// <summary>
        /// Iteration failed.
        /// </summary>
        public static hid_t BADITER => H5DLLImporter.Instance.GetCurrentHid("H5E_BADITER_g");

        /// <summary>
        /// Can&apos;t pack messages.
        /// </summary>
        public static hid_t CANTPACK => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTPACK_g");

        /// <summary>
        /// Can&apos;t reset object.
        /// </summary>
        public static hid_t CANTRESET => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTRESET_g");

        /// <summary>
        /// Unable to rename object.
        /// </summary>
        public static hid_t CANTRENAME => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTRENAME_g");

        /// <summary>
        /// System error message.
        /// </summary>
        public static hid_t SYSERRSTR => H5DLLImporter.Instance.GetCurrentHid("H5E_SYSERRSTR_g");

        /// <summary>
        /// Requested filter is not available.
        /// </summary>
        public static hid_t NOFILTER => H5DLLImporter.Instance.GetCurrentHid("H5E_NOFILTER_g");

        /// <summary>
        /// Callback failed.
        /// </summary>
        public static hid_t CALLBACK => H5DLLImporter.Instance.GetCurrentHid("H5E_CALLBACK_g");

        /// <summary>
        /// Error from filter &apos;can apply&apos; callback.
        /// </summary>
        public static hid_t CANAPPLY => H5DLLImporter.Instance.GetCurrentHid("H5E_CANAPPLY_g");

        /// <summary>
        /// Error from filter &apos;set local&apos; callback.
        /// </summary>
        public static hid_t SETLOCAL => H5DLLImporter.Instance.GetCurrentHid("H5E_SETLOCAL_g");

        /// <summary>
        /// Filter present but encoding disabled.
        /// </summary>
        public static hid_t NOENCODER => H5DLLImporter.Instance.GetCurrentHid("H5E_NOENCODER_g");

        /// <summary>
        /// Filter operation failed.
        /// </summary>
        public static hid_t CANTFILTER => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTFILTER_g");

        /// <summary>
        /// Can&apos;t open object.
        /// </summary>
        public static hid_t CANTOPENOBJ => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTOPENOBJ_g");

        /// <summary>
        /// Can&apos;t close object.
        /// </summary>
        public static hid_t CANTCLOSEOBJ => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCLOSEOBJ_g");

        /// <summary>
        /// Name component is too long.
        /// </summary>
        public static hid_t COMPLEN => H5DLLImporter.Instance.GetCurrentHid("H5E_COMPLEN_g");

        /// <summary>
        /// Problem with path to object.
        /// </summary>
        public static hid_t PATH => H5DLLImporter.Instance.GetCurrentHid("H5E_PATH_g");

        /// <summary>
        /// No error.
        /// </summary>
        public static hid_t NONE_MINOR => H5DLLImporter.Instance.GetCurrentHid("H5E_NONE_MINOR_g");

        /// <summary>
        /// Can&apos;t open directory or file.
        /// </summary>
        public static hid_t OPENERROR => H5DLLImporter.Instance.GetCurrentHid("H5E_OPENERROR_g");

        /// <summary>
        /// File already exists.
        /// </summary>
        public static hid_t FILEEXISTS => H5DLLImporter.Instance.GetCurrentHid("H5E_FILEEXISTS_g");

        /// <summary>
        /// File already open.
        /// </summary>
        public static hid_t FILEOPEN => H5DLLImporter.Instance.GetCurrentHid("H5E_FILEOPEN_g");

        /// <summary>
        /// Unable to create file.
        /// </summary>
        public static hid_t CANTCREATE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCREATE_g");

        /// <summary>
        /// Unable to open file.
        /// </summary>
        public static hid_t CANTOPENFILE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTOPENFILE_g");

        /// <summary>
        /// Unable to close file.
        /// </summary>
        public static hid_t CANTCLOSEFILE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCLOSEFILE_g");

        /// <summary>
        /// Not an HDF5 file.
        /// </summary>
        public static hid_t NOTHDF5 => H5DLLImporter.Instance.GetCurrentHid("H5E_NOTHDF5_g");

        /// <summary>
        /// Bad file ID accessed.
        /// </summary>
        public static hid_t BADFILE => H5DLLImporter.Instance.GetCurrentHid("H5E_BADFILE_g");

        /// <summary>
        /// File has been truncated.
        /// </summary>
        public static hid_t TRUNCATED => H5DLLImporter.Instance.GetCurrentHid("H5E_TRUNCATED_g");

        /// <summary>
        /// File mount error.
        /// </summary>
        public static hid_t MOUNT => H5DLLImporter.Instance.GetCurrentHid("H5E_MOUNT_g");

        /// <summary>
        /// Unable to find ID group information.
        /// </summary>
        public static hid_t BADGROUP => H5DLLImporter.Instance.GetCurrentHid("H5E_BADGROUP_g");

        /// <summary>
        /// Unable to register new ID.
        /// </summary>
        public static hid_t CANTREGISTER => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTREGISTER_g");

        /// <summary>
        /// Unable to increment reference count.
        /// </summary>
        public static hid_t CANTINC => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTINC_g");

        /// <summary>
        /// Unable to decrement reference count.
        /// </summary>
        public static hid_t CANTDEC => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTDEC_g");

        /// <summary>
        /// Out of IDs for group.
        /// </summary>
        public static hid_t NOIDS => H5DLLImporter.Instance.GetCurrentHid("H5E_NOIDS_g");

        /// <summary>
        /// Unable to flush data from cache.
        /// </summary>
        public static hid_t CANTFLUSH => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTFLUSH_g");

        /// <summary>
        /// Unable to serialize data from cache.
        /// </summary>
        public static hid_t CANTSERIALIZE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSERIALIZE_g");

        /// <summary>
        /// Unable to load metadata into cache.
        /// </summary>
        public static hid_t CANTLOAD => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTLOAD_g");

        /// <summary>
        /// Protected metadata error.
        /// </summary>
        public static hid_t PROTECT => H5DLLImporter.Instance.GetCurrentHid("H5E_PROTECT_g");

        /// <summary>
        /// Metadata not currently cached.
        /// </summary>
        public static hid_t NOTCACHED => H5DLLImporter.Instance.GetCurrentHid("H5E_NOTCACHED_g");

        /// <summary>
        /// Internal error detected.
        /// </summary>
        public static hid_t SYSTEM => H5DLLImporter.Instance.GetCurrentHid("H5E_SYSTEM_g");

        /// <summary>
        /// Unable to insert metadata into cache.
        /// </summary>
        public static hid_t CANTINS => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTINS_g");

        /// <summary>
        /// Unable to protect metadata.
        /// </summary>
        public static hid_t CANTPROTECT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTPROTECT_g");

        /// <summary>
        /// Unable to unprotect metadata.
        /// </summary>
        public static hid_t CANTUNPROTECT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNPROTECT_g");

        /// <summary>
        /// Unable to pin cache entry.
        /// </summary>
        public static hid_t CANTPIN => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTPIN_g");

        /// <summary>
        /// Unable to un-pin cache entry.
        /// </summary>
        public static hid_t CANTUNPIN => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNPIN_g");

        /// <summary>
        /// Unable to mark a pinned entry as dirty.
        /// </summary>
        public static hid_t CANTMARKDIRTY => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMARKDIRTY_g");

        /// <summary>
        /// Unable to mark metadata as dirty.
        /// </summary>
        public static hid_t CANTDIRTY => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTDIRTY_g");

        /// <summary>
        /// Unable to expunge a metadata cache entry.
        /// </summary>
        public static hid_t CANTEXPUNGE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTEXPUNGE_g");

        /// <summary>
        /// Unable to resize a metadata cache entry.
        /// </summary>
        public static hid_t CANTRESIZE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTRESIZE_g");

        /// <summary>
        /// Link traversal failure.
        /// </summary>
        public static hid_t TRAVERSE => H5DLLImporter.Instance.GetCurrentHid("H5E_TRAVERSE_g");

        /// <summary>
        /// Too many soft links in path.
        /// </summary>
        public static hid_t NLINKS => H5DLLImporter.Instance.GetCurrentHid("H5E_NLINKS_g");

        /// <summary>
        /// Link class not registered.
        /// </summary>
        public static hid_t NOTREGISTERED => H5DLLImporter.Instance.GetCurrentHid("H5E_NOTREGISTERED_g");

        /// <summary>
        /// Can&apos;t move object.
        /// </summary>
        public static hid_t CANTMOVE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMOVE_g");

        /// <summary>
        /// Can&apos;t sort objects.
        /// </summary>
        public static hid_t CANTSORT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSORT_g");

        /// <summary>
        /// Some MPI function failed.
        /// </summary>
        public static hid_t MPI => H5DLLImporter.Instance.GetCurrentHid("H5E_MPI_g");

        /// <summary>
        /// MPI Error String.
        /// </summary>
        public static hid_t MPIERRSTR => H5DLLImporter.Instance.GetCurrentHid("H5E_MPIERRSTR_g");

        /// <summary>
        /// Can&apos;t receive data.
        /// </summary>
        public static hid_t CANTRECV => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTRECV_g");

        /// <summary>
        /// Can&apos;t clip hyperslab region.
        /// </summary>
        public static hid_t CANTCLIP => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCLIP_g");

        /// <summary>
        /// Can&apos;t count elements.
        /// </summary>
        public static hid_t CANTCOUNT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCOUNT_g");

        /// <summary>
        /// Can&apos;t select hyperslab.
        /// </summary>
        public static hid_t CANTSELECT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSELECT_g");

        /// <summary>
        /// Can&apos;t move to next iterator location.
        /// </summary>
        public static hid_t CANTNEXT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTNEXT_g");

        /// <summary>
        /// Invalid selection.
        /// </summary>
        public static hid_t BADSELECT => H5DLLImporter.Instance.GetCurrentHid("H5E_BADSELECT_g");

        /// <summary>
        /// Can&apos;t compare objects.
        /// </summary>
        public static hid_t CANTCOMPARE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCOMPARE_g");

        /// <summary>
        /// Information is uinitialized.
        /// </summary>
        public static hid_t UNINITIALIZED => H5DLLImporter.Instance.GetCurrentHid("H5E_UNINITIALIZED_g");

        /// <summary>
        /// Feature is unsupported.
        /// </summary>
        public static hid_t UNSUPPORTED => H5DLLImporter.Instance.GetCurrentHid("H5E_UNSUPPORTED_g");

        /// <summary>
        /// Inappropriate type.
        /// </summary>
        public static hid_t BADTYPE => H5DLLImporter.Instance.GetCurrentHid("H5E_BADTYPE_g");

        /// <summary>
        /// Out of range.
        /// </summary>
        public static hid_t BADRANGE => H5DLLImporter.Instance.GetCurrentHid("H5E_BADRANGE_g");

        /// <summary>
        /// Bad value.
        /// </summary>
        public static hid_t BADVALUE => H5DLLImporter.Instance.GetCurrentHid("H5E_BADVALUE_g");

        /// <summary>
        /// Object not found.
        /// </summary>
        public static hid_t NOTFOUND => H5DLLImporter.Instance.GetCurrentHid("H5E_NOTFOUND_g");

        /// <summary>
        /// Object already exists.
        /// </summary>
        public static hid_t EXISTS => H5DLLImporter.Instance.GetCurrentHid("H5E_EXISTS_g");

        /// <summary>
        /// Unable to encode value.
        /// </summary>
        public static hid_t CANTENCODE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTENCODE_g");

        /// <summary>
        /// Unable to decode value.
        /// </summary>
        public static hid_t CANTDECODE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTDECODE_g");

        /// <summary>
        /// Unable to split node.
        /// </summary>
        public static hid_t CANTSPLIT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSPLIT_g");

        /// <summary>
        /// Unable to redistribute records.
        /// </summary>
        public static hid_t CANTREDISTRIBUTE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTREDISTRIBUTE_g");

        /// <summary>
        /// Unable to swap records.
        /// </summary>
        public static hid_t CANTSWAP => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTSWAP_g");

        /// <summary>
        /// Unable to insert object.
        /// </summary>
        public static hid_t CANTINSERT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTINSERT_g");

        /// <summary>
        /// Unable to list node.
        /// </summary>
        public static hid_t CANTLIST => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTLIST_g");

        /// <summary>
        /// Unable to modify record.
        /// </summary>
        public static hid_t CANTMODIFY => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMODIFY_g");

        /// <summary>
        /// Unable to remove object.
        /// </summary>
        public static hid_t CANTREMOVE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTREMOVE_g");

        /// <summary>
        /// Can&apos;t convert datatypes.
        /// </summary>
        public static hid_t CANTCONVERT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCONVERT_g");

        /// <summary>
        /// Bad size for object.
        /// </summary>
        public static hid_t BADSIZE => H5DLLImporter.Instance.GetCurrentHid("H5E_BADSIZE_g");
        /// <summary>API Context.</summary>
        public static hid_t CONTEXT => H5DLLImporter.Instance.GetCurrentHid("H5E_CONTEXT_g");

        /// <summary>Event Set.</summary>
        public static hid_t EVENTSET => H5DLLImporter.Instance.GetCurrentHid("H5E_EVENTSET_g");

        /// <summary>Object ID.</summary>
        public static hid_t ID => H5DLLImporter.Instance.GetCurrentHid("H5E_ID_g");

        /// <summary>General library infrastructure.</summary>
        public static hid_t LIB => H5DLLImporter.Instance.GetCurrentHid("H5E_LIB_g");

        /// <summary>Map.</summary>
        public static hid_t MAP => H5DLLImporter.Instance.GetCurrentHid("H5E_MAP_g");

        /// <summary>Page Buffering.</summary>
        public static hid_t PAGEBUF => H5DLLImporter.Instance.GetCurrentHid("H5E_PAGEBUF_g");

        /// <summary>R-Tree spatial index.</summary>
        public static hid_t RTREE => H5DLLImporter.Instance.GetCurrentHid("H5E_RTREE_g");

        /// <summary>Threadsafety.</summary>
        public static hid_t THREADSAFE => H5DLLImporter.Instance.GetCurrentHid("H5E_THREADSAFE_g");

        /// <summary>Virtual Object Layer.</summary>
        public static hid_t VOL => H5DLLImporter.Instance.GetCurrentHid("H5E_VOL_g");

        /// <summary>Can't cancel operation.</summary>
        public static hid_t CANTCANCEL => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCANCEL_g");

        /// <summary>Can't wait on operation.</summary>
        public static hid_t CANTWAIT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTWAIT_g");

        /// <summary>Unable to check for record.</summary>
        public static hid_t CANTFIND => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTFIND_g");

        /// <summary>Unable to mark metadata as clean.</summary>
        public static hid_t CANTCLEAN => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTCLEAN_g");

        /// <summary>Unable to mark a pinned entry as clean.</summary>
        public static hid_t CANTMARKCLEAN => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMARKCLEAN_g");

        /// <summary>Unable to mark an entry as serialized.</summary>
        public static hid_t CANTMARKSERIALIZED => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMARKSERIALIZED_g");

        /// <summary>Unable to mark an entry as unserialized.</summary>
        public static hid_t CANTMARKUNSERIALIZED => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTMARKUNSERIALIZED_g");

        /// <summary>Unable to tag metadata in the cache.</summary>
        public static hid_t CANTTAG => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTTAG_g");

        /// <summary>Unable to mark metadata as unserialized.</summary>
        public static hid_t CANTUNSERIALIZE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNSERIALIZE_g");

        /// <summary>Failure in the cache logging framework.</summary>
        public static hid_t LOGGING => H5DLLImporter.Instance.GetCurrentHid("H5E_LOGGING_g");

        /// <summary>Internal states are inconsistent.</summary>
        public static hid_t INCONSISTENTSTATE => H5DLLImporter.Instance.GetCurrentHid("H5E_INCONSISTENTSTATE_g");

        /// <summary>Unable to delete file.</summary>
        public static hid_t CANTDELETEFILE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTDELETEFILE_g");

        /// <summary>Unable to lock file.</summary>
        public static hid_t CANTLOCKFILE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTLOCKFILE_g");

        /// <summary>Unable to unlock file.</summary>
        public static hid_t CANTUNLOCKFILE => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTUNLOCKFILE_g");

        /// <summary>File unmount error.</summary>
        public static hid_t UNMOUNT => H5DLLImporter.Instance.GetCurrentHid("H5E_UNMOUNT_g");

        /// <summary>Unable to find ID information (already closed?).</summary>
        public static hid_t BADID => H5DLLImporter.Instance.GetCurrentHid("H5E_BADID_g");

        /// <summary>Can't put value.</summary>
        public static hid_t CANTPUT => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTPUT_g");

        /// <summary>Can't gather data.</summary>
        public static hid_t CANTGATHER => H5DLLImporter.Instance.GetCurrentHid("H5E_CANTGATHER_g");

        /// <summary>Can't perform independent IO.</summary>
        public static hid_t NO_INDEPENDENT => H5DLLImporter.Instance.GetCurrentHid("H5E_NO_INDEPENDENT_g");

    }
}
