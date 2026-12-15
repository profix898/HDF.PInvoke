using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>Owns one temporary file and closes dependent identifiers in reverse order before reopening it.</summary>
    internal sealed class TestFile : IDisposable
    {
        private readonly Stack<(long Id, Func<long, int> Close)> handles = new();

        /// <summary>Identifies the same private file across close and reopen operations.</summary>
        private readonly string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".h5");

        /// <summary>Creates a file with the requested access properties.</summary>
        internal TestFile(long access = H5P.DEFAULT)
        {
            Id = Own(H5F.create(path, H5F.ACC_TRUNC, H5P.DEFAULT, access), H5F.close);
        }

        /// <summary>Gets the currently open file identifier.</summary>
        internal long Id { get; private set; }

        /// <summary>Registers a newly owned identifier, excluding borrowed globals.</summary>
        internal long Own(long id, Func<long, int> close, [CallerMemberName] string caller = "")
        {
            Assert.IsTrue(id >= 0, $"Invalid identifier in {caller} ({close.Method.DeclaringType.Name}).");
            handles.Push((id, close));
            return id;
        }

        /// <summary>Checks an HDF5 status code.</summary>
        internal static void Check(int status, [CallerLineNumber] int line = 0) =>
            Assert.IsTrue(status >= 0, $"HDF5 call failed on line {line}.");

        /// <summary>Creates an owned property list.</summary>
        internal long List(long kind) => Own(H5P.create(kind), H5P.close);

        /// <summary>Creates a scalar or simple dataspace.</summary>
        internal long Space(params ulong[] dims) => Own(dims.Length == 0 ? H5S.create(H5S.class_t.SCALAR) :
            H5S.create_simple(dims.Length, dims, null), H5S.close);

        /// <summary>Creates an owned dataset.</summary>
        internal long Create(long type, long space, long properties = H5P.DEFAULT, string name = "data") =>
            Own(H5D.create(Id, name, type, space, H5P.DEFAULT, properties), H5D.close);

        /// <summary>Opens a persisted dataset.</summary>
        internal long Open(string name = "data") => Own(H5D.open(Id, name), H5D.close);

        /// <summary>Closes all handles so subsequent assertions exercise the persisted file.</summary>
        internal void Reopen()
        {
            CloseAll();
            Id = Own(H5F.open(path, H5F.ACC_RDONLY), H5F.close);
        }

        /// <summary>Attempts every close even when one handle reports an error.</summary>
        private void CloseAll()
        {
            int failures = 0;
            while (handles.Count > 0)
            {
                var handle = handles.Pop();
                if (handle.Close(handle.Id) < 0) failures++;
            }

            Assert.AreEqual(0, failures, "Failed to close owned HDF5 identifiers.");
        }

        /// <summary>Releases native resources and deletes the temporary file.</summary>
        public void Dispose()
        {
            try { CloseAll(); }
            finally { File.Delete(path); }
        }
    }
}
