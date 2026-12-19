using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HDF.PInvoke;

/// <summary>Exercises process-wide state and long-running workloads without sharing native state with MSTest.</summary>
internal static unsafe class NativeStress
{
    /// <summary>Runs a short isolated check or the optional stress workload in this process.</summary>
    internal static bool Run(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("--global-state" or "--stress" or "--swmr-reader"))
        {
            return false;
        }

        Check(H5.open());
        Check(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero));
        try
        {
            if (args[0] == "--global-state")
            {
                GlobalState();
                Console.WriteLine("PASS: free-list limits, datatype locking and converter removal");
            }
            else if (args[0] == "--swmr-reader")
            {
                ReadPublishedRows(args[1]);
            }
            else
            {
                var directory = Directory.CreateTempSubdirectory("hdf-stress-");
                try
                {
                    RepeatedTransfers(Path.Combine(directory.FullName, "strings.h5"));
                    SparseStorage(Path.Combine(directory.FullName, "sparse.h5"));
                    PublishRows(Path.Combine(directory.FullName, "stream.h5"));
                }
                finally
                {
                    directory.Delete(recursive: true);
                }
            }
        }
        finally
        {
            Check(H5.close());
        }

        return true;
    }

    /// <summary>Reports the native error stack and the failed call before terminating a scenario.</summary>
    private static long Check(long result, [CallerArgumentExpression(nameof(result))] string operation = "")
    {
        if (result < 0)
        {
            H5E.print(H5E.DEFAULT, IntPtr.Zero);
            throw new InvalidOperationException(operation);
        }

        return result;
    }

    /// <summary>Identifies the failed invariant in the subprocess log.</summary>
    private static void Require(bool condition, [CallerArgumentExpression(nameof(condition))] string assertion = "")
    {
        if (!condition) throw new InvalidOperationException(assertion);
    }

    /// <summary>Releases only identifiers obtained in the current operation, in reverse order.</summary>
    private sealed class Scope : IDisposable
    {
        private readonly Stack<(long Id, Func<long, int> Release)> handles = new();

        /// <summary>Records a valid identifier and the function responsible for closing it.</summary>
        internal long Own(long id, Func<long, int> release, [CallerArgumentExpression(nameof(id))] string operation = "")
        {
            handles.Push((Check(id, operation), release));
            return id;
        }

        /// <summary>Releases dependent objects before their owners.</summary>
        public void Dispose()
        {
            while (handles.TryPop(out var handle)) Check(handle.Release(handle.Id));
        }
    }

    /// <summary>Uses tagged private types so registering a conversion never replaces a built-in path.</summary>
    private static void GlobalState()
    {
        Check(H5.set_free_list_limits(0, 0, 0, 0, 0, 0));
        using var scope = new Scope();
        long source = scope.Own(H5T.create(H5T.class_t.OPAQUE, (IntPtr)1), H5T.close);
        long target = scope.Own(H5T.create(H5T.class_t.OPAQUE, (IntPtr)1), H5T.close);
        Check(H5T.set_tag(source, "source"));
        Check(H5T.set_tag(target, "destination"));
        int converted = 0, released = 0;
        H5T.conv_t converter = (_, _, state, count, _, _, buffer, _, _) =>
        {
            var data = (H5T.cdata_t*)state;
            switch (data->command)
            {
                case H5T.cmd_t.INIT:
                    data->need_bkg = H5T.bkg_t.NO;
                    break;
                case H5T.cmd_t.CONV:
                    if (count != (IntPtr)1 || buffer == IntPtr.Zero) return -1;
                    *(byte*)buffer ^= 0xff;
                    converted++;
                    break;
                case H5T.cmd_t.FREE:
                    released++;
                    break;
            }
            return 0;
        };

        const string name = "test-invert";
        Check(H5T.register(H5T.pers_t.HARD, name, source, target, converter));
        byte value = 42;
        try
        {
            Check(H5T.convert(source, target, (IntPtr)1, (IntPtr)(&value), IntPtr.Zero));
            Require(value == 213 && converted == 1);
        }
        finally
        {
            Check(H5T.unregister(H5T.pers_t.HARD, name, source, target, converter));
        }

        Require(released == 1);
        Require(H5T.convert(source, target, (IntPtr)1, (IntPtr)(&value), IntPtr.Zero) < 0);
        Require(value == 213 && converted == 1);

        // A locked transient type belongs to HDF5 until library shutdown.
        long locked = Check(H5T.copy(H5T.STD_I32LE));
        Check(H5T.lock_datatype(locked));
        Require(H5T.set_size(locked, (IntPtr)8) < 0);
        Require(H5T.get_size(locked) == (IntPtr)4);

        // HDF5 includes live blocks in these totals. Collection can only release unused blocks.
        Check(H5.get_free_list_sizes(out var regular, out var arrays, out var blocks, out _));
        Check(H5.garbage_collect());
        Check(H5.get_free_list_sizes(out var afterRegular, out var afterArrays, out var afterBlocks, out _));
        Require(afterRegular <= regular && afterArrays <= arrays && afterBlocks <= blocks);
    }

    /// <summary>Counts real native allocation callbacks independently of the managed string helper.</summary>
    private sealed class AllocationCounter
    {
        internal int Allocated;
        internal int Freed;

        /// <summary>Counts successful allocations and signals allocation failure to HDF5.</summary>
        internal IntPtr Allocate(IntPtr size, IntPtr _)
        {
            try
            {
                var block = Marshal.AllocHGlobal(size);
                Allocated++;
                return block;
            }
            catch (OutOfMemoryException)
            {
                return IntPtr.Zero;
            }
        }

        /// <summary>Frees a non-null block returned by the allocation callback.</summary>
        internal void Free(IntPtr pointer, IntPtr _)
        {
            if (pointer == IntPtr.Zero) return;
            Marshal.FreeHGlobal(pointer);
            Freed++;
        }
    }

    /// <summary>Checks allocation balance, cleanup, callback replacement and repeated failure recovery.</summary>
    private static void RepeatedTransfers(string path)
    {
        using var scope = new Scope();
        long file = scope.Own(H5F.create(path, H5F.ACC_TRUNC), H5F.close);
        long space = scope.Own(H5S.create_simple(1, new ulong[] { 4 }, null), H5S.close);
        long type = scope.Own(H5T.copy(H5T.C_S1), H5T.close);
        Check(H5T.set_size(type, H5T.VARIABLE));
        Check(H5T.set_cset(type, H5T.cset_t.UTF8));
        long dataset = scope.Own(H5D.create(file, "strings", type, space), H5D.close);
        long attr = scope.Own(H5A.create(dataset, "labels", type, space), H5A.close);
        long transfer = scope.Own(H5P.create(H5P.DATASET_XFER), H5P.close);
        var counter = new AllocationCounter();
        Check(H5P.set_vlen_mem_manager(transfer, counter.Allocate, IntPtr.Zero, counter.Free, IntPtr.Zero));
        var baseline = H5F.get_obj_count(file, H5F.OBJ_ALL);
        Require(baseline.ToInt64() > 0);
        IntPtr* slots = stackalloc IntPtr[4];
        int callbacks = 0;
        var longText = new string('λ', 4097);

        for (int batch = 0; batch < 32; batch++)
        {
            int generation = batch;
            Check(H5E.set_auto(H5E.DEFAULT, (_, context) =>
            {
                if (context == (IntPtr)generation) callbacks++;
                return 0;
            }, (IntPtr)batch));
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            for (int i = 0; i < 64; i++)
            {
                using var iteration = new Scope();
                long reopened = iteration.Own(H5F.open(path, H5F.ACC_RDWR), H5F.close);
                Require(H5D.open(reopened, "absent") < 0);
                Require(callbacks == batch * 64 + i + 1);
                long temporary = iteration.Own(H5D.create_anon(reopened, H5T.NATIVE_INT, space), H5D.close);
                Require(H5I.is_valid(temporary) > 0);

                string[] expected = [$"第{batch}-{i}🌍", null, "", longText];
                Check(H5D.write_utf8_strings(dataset, expected));
                Check(H5A.write_utf8_strings(attr, expected));
#if !HDF_LEGACY
                // Abort on different elements, then reuse both handles in the ordinary reads below.
                int stop = i % expected.Length;
                try
                {
                    if ((batch & 1) == 0)
                    {
                        Check(H5D.read_utf8_strings(dataset, FailAtIndex));
                    }
                    else
                    {
                        Check(H5A.read_utf8_strings(attr, FailAtIndex));
                    }

                    throw new InvalidOperationException("The failing visitor was not invoked.");
                }
                catch (OperationCanceledException)
                {
                    // The visitor's exception must survive native cleanup.
                }

                void FailAtIndex(long index, ReadOnlySpan<byte> _, bool isNull)
                {
                    if (index == stop) throw new OperationCanceledException();
                }
#endif
                Check(H5D.read_utf8_strings(dataset, out var values));
                Check(H5A.read_utf8_strings(attr, out var labels));
                Require(expected.SequenceEqual(values) && expected.SequenceEqual(labels));

                new Span<IntPtr>(slots, 4).Clear();
                int before = counter.Allocated;
                Check(H5D.read(dataset, type, space, H5S.ALL, transfer, (IntPtr)slots));
                Check(H5T.reclaim(type, space, transfer, (IntPtr)slots));
                Require(counter.Allocated > before && counter.Freed == counter.Allocated);
            }

            Require(H5F.get_obj_count(file, H5F.OBJ_ALL) == baseline);
            Check(H5.garbage_collect());
        }

        Check(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero));
        Console.WriteLine($"PASS: 2048 reopen, anonymous dataset and UTF-8 cycles, {callbacks} error callbacks, {counter.Freed} allocations reclaimed");
    }

    /// <summary>Writes only the last chunk of a logical dataset larger than a 32-bit element count.</summary>
    private static void SparseStorage(string path)
    {
        const ulong length = (1UL << 33) + 19;
        using (var scope = new Scope())
        {
            long file = scope.Own(H5F.create(path, H5F.ACC_TRUNC), H5F.close);
            long space = scope.Own(H5S.create_simple(1, new[] { length }, null), H5S.close);
            long creation = scope.Own(H5P.create(H5P.DATASET_CREATE), H5P.close);
            Check(H5P.set_chunk(creation, 1, new ulong[] { 256 }));
            long dataset = scope.Own(H5D.create(file, "large", H5T.NATIVE_INT, space, 0, creation), H5D.close);
            Check(H5S.select_hyperslab(space, H5S.seloper_t.SET, new[] { length - 1 }, null, new ulong[] { 1 }, null));
            int value = 123456;
            Check(H5D.write(dataset, H5T.NATIVE_INT, H5S.BLOCK, space, 0, (IntPtr)(&value)));
        }

        using var read = new Scope();
        long input = read.Own(H5F.open(path, H5F.ACC_RDONLY), H5F.close);
        long data = read.Own(H5D.open(input, "large"), H5D.close);
        long selection = read.Own(H5D.get_space(data), H5S.close);
        Require(H5S.get_simple_extent_npoints(selection) == (long)length);
        Require(H5D.get_storage_size(data) == 1024);
        Check(H5S.select_elements(selection, H5S.seloper_t.SET, (IntPtr)2, new ulong[] { 0, length - 1 }));
        int* result = stackalloc int[2];
        Check(H5D.read(data, H5T.NATIVE_INT, H5S.BLOCK, selection, 0, (IntPtr)result));
        Require(result[0] == 0 && result[1] == 123456);
        Console.WriteLine("PASS: sparse 32 GiB dataset with one allocated chunk");
    }

    private const int Batches = 128;
    private const int BatchSize = 37;
    private const int TimeoutSeconds = 30;

    /// <summary>Holds the writer open while an independent reader verifies every published extent.</summary>
    private static void PublishRows(string path)
    {
        using var scope = new Scope();
        long access = scope.Own(H5P.create(H5P.FILE_ACCESS), H5P.close);
        Check(H5P.set_libver_bounds(access, H5F.libver_t.LATEST, H5F.libver_t.LATEST));
        long file = scope.Own(H5F.create(path, H5F.ACC_TRUNC, 0, access), H5F.close);
        long space = scope.Own(H5S.create_simple(1, new ulong[] { 0 }, new ulong[] { H5S.UNLIMITED }), H5S.close);
        long creation = scope.Own(H5P.create(H5P.DATASET_CREATE), H5P.close);
        Check(H5P.set_chunk(creation, 1, new ulong[] { 64 }));
        long dataset = scope.Own(H5D.create(file, "stream", H5T.NATIVE_INT, space, 0, creation), H5D.close);
        Check(H5F.start_swmr_write(file));

        var start = new ProcessStartInfo(Environment.ProcessPath)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };
        if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(typeof(NativeStress).Assembly.Location);
        }

        start.ArgumentList.Add("--swmr-reader");
        start.ArgumentList.Add(path);
        using var reader = Process.Start(start);
        try
        {
            // Handshake instead of sleeping so the reader cannot miss a publication.
            Require(Receive(reader.StandardOutput) == "ready");
            int* block = stackalloc int[BatchSize];
            for (int batch = 0; batch < Batches; batch++)
            {
                for (int i = 0; i < BatchSize; i++) block[i] = batch * BatchSize + i;
                Check(H5DO.append(dataset, 0, 0, (IntPtr)BatchSize, H5T.NATIVE_INT, (IntPtr)block));
                Check(H5D.flush(dataset));
                reader.StandardInput.WriteLine(batch);
                Require(Receive(reader.StandardOutput) == batch.ToString());
            }

            Require(reader.WaitForExit(TimeoutSeconds * 1000) && reader.ExitCode == 0);
        }
        finally
        {
            if (!reader.HasExited)
            {
                reader.Kill();
                reader.WaitForExit();
            }
        }

        Console.WriteLine($"PASS: SWMR reader verified {Batches} batches across chunk boundaries");
    }

    /// <summary>Refreshes metadata before reading each newly appended block in the child process.</summary>
    private static void ReadPublishedRows(string path)
    {
        using var scope = new Scope();
        long access = scope.Own(H5P.create(H5P.FILE_ACCESS), H5P.close);

        // A Windows shared byte-range lock blocks even the SWMR writer's subsequent flushes.
        // This private reader starts only after the parent has entered SWMR write mode.
        if (OperatingSystem.IsWindows())
        {
            Check(H5P.set_file_locking(access, 0, 0));
        }

        long file = scope.Own(H5F.open(path, H5F.ACC_RDONLY | H5F.ACC_SWMR_READ, access), H5F.close);
        long dataset = scope.Own(H5D.open(file, "stream"), H5D.close);
        using var input = new StreamReader(Console.OpenStandardInput());
        int* block = stackalloc int[BatchSize];
        Console.WriteLine("ready");
        for (int batch = 0; batch < Batches; batch++)
        {
            Require(Receive(input) == batch.ToString());
            Check(H5D.refresh(dataset));
            using var iteration = new Scope();
            long space = iteration.Own(H5D.get_space(dataset), H5S.close);
            Require(H5S.get_simple_extent_npoints(space) == (batch + 1) * BatchSize);
            Check(H5S.select_hyperslab(space, H5S.seloper_t.SET, new ulong[] { (ulong)(batch * BatchSize) }, null, new ulong[] { BatchSize }, null));
            Check(H5D.read(dataset, H5T.NATIVE_INT, H5S.BLOCK, space, 0, (IntPtr)block));
            for (int i = 0; i < BatchSize; i++) Require(block[i] == batch * BatchSize + i);
            Console.WriteLine(batch);
        }
    }

    /// <summary>Waits for the peer with a bounded timeout so a stalled transfer fails the test.</summary>
    private static string Receive(StreamReader reader) =>
        reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds)).GetAwaiter().GetResult()
        ?? throw new EndOfStreamException("The SWMR peer exited before acknowledgement.");
}
