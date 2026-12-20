using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using static HdfBenchmarks.Program;

namespace HdfBenchmarks;

/// <summary>Owns the HDF5 fixtures and supplies identical operations and validation to each worker.</summary>
internal sealed unsafe class Workloads : IDisposable
{
    /// <summary>Separates fixture preparation and correctness checks from the timed operation.</summary>
    internal delegate void Measure(string name, Action prepare, Action operation, Action verify);

    private readonly Stack<Action> cleanup = new();
    private readonly Measure measure;
    private readonly long file;

    /// <summary>Creates a new file to isolate this process from earlier runs.</summary>
    internal Workloads(string path, Measure measure)
    {
        this.measure = measure;
        file = Own(H5F.create(path, H5F.ACC_EXCL), H5F.close);
    }

    /// <summary>Registers a native handle for cleanup after the workloads finish.</summary>
    private long Own(long id, Func<long, int> close)
    {
        Check(id);
        cleanup.Push(() => Check(close(id)));
        return id;
    }

    /// <summary>Creates a one-dimensional dataspace owned by this fixture.</summary>
    private long Space(int count) => Own(H5S.create_simple(1, new[] { (ulong)count }, null), H5S.close);

    /// <summary>Runs each workload with deterministic payloads and shared validation.</summary>
    internal void Run()
    {
        if (Environment.GetEnvironmentVariable("HDF_BENCH_INVESTIGATION") == "strings")
        {
            TextAndErrors();
            return;
        }

        foreach (int count in new[] { 1, 1024, 131072 }) Numeric(count, false);
        Numeric(131072, true);
        StridedRead();
        foreach (int count in new[] { 1, 256 }) Attribute(count);
        foreach (int count in new[] { 1, 128 }) Strings(count);

#if NETFRAMEWORK
        // The numeric fixture retains its creation handle. Also time opening the last handle from scratch.
        Check(H5D.close(Check(H5D.create(file, "closed1", H5T.NATIVE_DOUBLE, Space(1)))));
        foreach (var name in new[] { "numbers1", "closed1" })
        {
            var label = name == "numbers1" ? "metadata.open-close" : "metadata.last-handle";
            var encoded = Encoding.UTF8.GetBytes(name + "\0");
            measure(label + ".direct", () => { }, () =>
            {
                fixed (byte* p = encoded) Check(Direct.Close(Check(Direct.Open(file, p, 0))));
            }, () => { });
            if (name == "closed1")
                measure(label, () => { }, () => Check(H5D.close(Check(H5D.open(file, name)))), () => { });
        }
#endif
        measure("metadata.open-close", () => { }, () => Check(H5D.close(Check(H5D.open(file, "numbers1")))), () => { });
    }

    /// <summary>Separates name encoding, successful cleanup, error preservation and string transfer costs.</summary>
    private void TextAndErrors()
    {
        Check(H5E.set_auto(H5E.DEFAULT, null, IntPtr.Zero));
        long type = H5T.NATIVE_INT;
        long space = Space(1);
        long dataset = Own(H5D.create(file, "probe", type, space), H5D.close);
        foreach (string name in new[] { "short", new string('x', 512), "Grüße東京" })
        {
            Own(H5D.create(file, name, type, space), H5D.close);
            string label = name.Length > 256 ? "long" : name == "short" ? "short" : "unicode";
            measure("open." + label, () => { }, () => Check(H5D.close(Check(H5D.open(file, name)))), () => { });
            measure("name." + label, () => { }, () =>
            {
                if (H5L.exists(file, name) <= 0) throw new InvalidOperationException("Missing link.");
            }, () => { });
        }

        measure("cleanup.close", () => { }, () => Check(H5S.close(Check(H5D.get_space(dataset)))), () => { });
        measure("cleanup.query", () => { }, () =>
        {
            long temporary = Check(H5D.get_space(dataset));
            if (H5E.get_num(H5E.DEFAULT).ToInt64() != 0) throw new InvalidOperationException("Unexpected error.");
            Check(H5S.close(temporary));
        }, () => { });

        foreach (bool preserve in new[] { false, true })
        {
            measure(preserve ? "error.preserve" : "error.discard", () => { }, () =>
            {
                long temporary = Check(H5D.get_space(dataset));
                if (H5D.get_space(-1) >= 0) throw new InvalidOperationException("Expected a failed call.");
                long stack = preserve ? Check(H5E.get_current_stack()) : 0;
                Check(H5S.close(temporary));
                if (preserve) Check(H5E.set_current_stack(stack));
            }, () =>
            {
                if ((H5E.get_num(H5E.DEFAULT).ToInt64() > 0) != preserve)
                    throw new InvalidOperationException("Unexpected error stack.");
                Check(H5E.clear(H5E.DEFAULT));
            });
        }

#if MODERN_BINDINGS
        var value = new int[1];
        measure("cleanup.span-read", () => { },
            () => Check(H5D.read<int>(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, value.AsSpan())), () => { });

        // An invalid memory type fails after acquiring the temporary dataspace.
        measure("error.span-read", () => { }, () =>
        {
            if (H5D.read<int>(dataset, -1, H5S.ALL, H5S.ALL, H5P.DEFAULT, value.AsSpan()) >= 0)
                throw new InvalidOperationException("Expected an invalid memory type.");
        }, () => Check(H5E.clear(H5E.DEFAULT)));
#endif
#if !OLD_RELEASE
        long text = Own(H5T.create_variable_utf8_string(), H5T.close);
        long scalar = Own(H5S.create(H5S.class_t.SCALAR), H5S.close);
        long attribute = Own(H5A.create(dataset, "title", text, scalar), H5A.close);
        const string title = "Grüße 東京";
        string actual = null;
        void Read() => Check(H5A.read_utf8_string(attribute, out actual));
        void Write() => Check(H5A.write_utf8_string(attribute, title));
        void Verify()
        {
            if (actual != title) throw new InvalidOperationException("Incorrect attribute text.");
        }

        measure("utf8.scalar.write", () => Check(H5A.write_utf8_string(attribute, "")), Write, () => { Read(); Verify(); });
        measure("utf8.scalar.read", () => { Write(); actual = null; }, Read, Verify);
#endif
        foreach (int count in new[] { 1, 128, 4096 }) Strings(count);
    }

    /// <summary>Measures numeric transfers with optional chunk compression.</summary>
    private void Numeric(int count, bool deflate)
    {
        long type = H5T.NATIVE_DOUBLE;
        long space = Space(count);
        long properties = H5P.DEFAULT;
        if (deflate)
        {
            properties = Own(H5P.create(H5P.DATASET_CREATE), H5P.close);
            Check(H5P.set_chunk(properties, 1, new ulong[] { 4096 }));
            Check(H5P.set_deflate(properties, 6));
        }

        string name = (deflate ? "deflate" : "numbers") + count;
        long dataset = Own(H5D.create(file, name, type, space, H5P.DEFAULT, properties), H5D.close);
        var values = Enumerable.Range(0, count).Select(i => (double)(i % 997 + 1)).ToArray();
        var result = new double[count];

        void Write(double[] source)
        {
            fixed (double* p = source) Check(H5D.write(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
        }

        void Read(double[] destination)
        {
            fixed (double* p = destination) Check(H5D.read(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
        }

        if (deflate)
        {
            Transfers(name, values, result, Write, Read,
                () => { Write(values); Check(H5F.flush(file, H5F.scope_t.GLOBAL)); }, () => Read(result), ".write-flush");
            return;
        }

        Transfers(name, values, result, Write, Read, () => Write(values), () => Read(result));
#if MODERN_BINDINGS
        Transfers(name + ".span", values, result, Write, Read,
            () => Check(H5D.write<double>(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, values.AsSpan())),
            () => Check(H5D.read<double>(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, result.AsSpan())));
#endif
    }

    /// <summary>Measures reading a regularly spaced selection into contiguous memory.</summary>
    private void StridedRead()
    {
        const int count = 16384;
        var source = Enumerable.Range(1, count).ToArray();
        long type = H5T.NATIVE_INT;
        long fileSpace = Space(count);
        long memorySpace = Space(count / 4);
        long dataset = Own(H5D.create(file, "strided", type, fileSpace), H5D.close);
        fixed (int* p = source) Check(H5D.write(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));

        ulong start = 0, stride = 4, selected = count / 4, block = 1;
        Check(H5S.select_hyperslab(fileSpace, H5S.seloper_t.SET, &start, &stride, &selected, &block));
        var result = new int[count / 4];
        var expected = source.Where((_, i) => i % 4 == 0).ToArray();
        void Read()
        {
            fixed (int* p = result) Check(H5D.read(dataset, type, memorySpace, fileSpace, H5P.DEFAULT, (IntPtr)p));
        }

        measure("hyperslab.stride4.read", () => Array.Clear(result, 0, result.Length), Read, () => Equal(expected, result));
    }

    /// <summary>Measures numeric attribute transfers for the specified element count.</summary>
    private void Attribute(int count)
    {
        long type = H5T.NATIVE_INT;
        long attribute = Own(H5A.create(file, "attr" + count, type, Space(count)), H5A.close);
        var values = Enumerable.Range(1, count).ToArray();
        var result = new int[count];

        void Write(int[] source)
        {
            fixed (int* p = source) Check(H5A.write(attribute, type, (IntPtr)p));
        }

        void Read(int[] destination)
        {
            fixed (int* p = destination) Check(H5A.read(attribute, type, (IntPtr)p));
        }

        Transfers("attribute" + count, values, result, Write, Read, () => Write(values), () => Read(result));
    }

    /// <summary>Compares fixed-width and variable-length UTF-8 transfers, including reclamation.</summary>
    private void Strings(int count)
    {
        const int width = 32;
        var strings = Enumerable.Range(0, count).Select(i => "Grüße 東京 " + i).ToArray();
        var bytes = new byte[count * width];
        for (int i = 0; i < count; i++)
            Encoding.UTF8.GetBytes(strings[i], 0, strings[i].Length, bytes, i * width);

        var result = new byte[bytes.Length];
        long space = Space(count);
        long type = Own(H5T.copy(H5T.C_S1), H5T.close);
        Check(H5T.set_size(type, (IntPtr)width));
        Check(H5T.set_cset(type, H5T.cset_t.UTF8));
        long dataset = Own(H5D.create(file, "text" + count, type, space), H5D.close);

        void Write(byte[] source)
        {
            fixed (byte* p = source) Check(H5D.write(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
        }

        void Read(byte[] destination)
        {
            fixed (byte* p = destination) Check(H5D.read(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
        }

        Transfers("utf8.fixed" + count, bytes, result, Write, Read, () => Write(bytes), () => Read(result));

        long variableType = Own(H5T.copy(H5T.C_S1), H5T.close);
        Check(H5T.set_size(variableType, H5T.VARIABLE));
        Check(H5T.set_cset(variableType, H5T.cset_t.UTF8));
        long variable = Own(H5D.create(file, "variable" + count, variableType, space), H5D.close);
        var empty = Enumerable.Repeat(string.Empty, count).ToArray();
        string[] decoded = null;
        void Verify() => Equal(strings, decoded);
        void RawWrite(string[] input)
        {
            // Keep each encoded, NUL-terminated string pinned until the synchronous native call returns.
            var pins = new GCHandle[input.Length];
            var pointers = new IntPtr[input.Length];
            try
            {
                for (int i = 0; i < input.Length; i++)
                {
                    pins[i] = GCHandle.Alloc(Encoding.UTF8.GetBytes(input[i] + "\0"), GCHandleType.Pinned);
                    pointers[i] = pins[i].AddrOfPinnedObject();
                }
                fixed (IntPtr* p = pointers) Check(H5D.write(variable, variableType, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
            }
            finally
            {
                foreach (var pin in pins)
                    if (pin.IsAllocated) pin.Free();
            }
        }

        void RawRead(bool direct = false)
        {
            var pointers = new IntPtr[count];
            decoded = new string[count];
            fixed (IntPtr* p = pointers)
            {
#if NETFRAMEWORK
                if (direct) Check(Direct.Read(variable, variableType, 0, 0, 0, (IntPtr)p));
                else
#endif
                Check(H5D.read(variable, variableType, H5S.ALL, H5S.ALL, H5P.DEFAULT, (IntPtr)p));
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        byte* text = (byte*)p[i];
                        int length = 0;
                        while (text[length] != 0) length++;
                        decoded[i] = Encoding.UTF8.GetString(text, length);
                    }
                }
                finally
                {
#if NETFRAMEWORK
                    if (direct) Check(Direct.Reclaim(variableType, space, 0, (IntPtr)p));
                    else
#endif
                    Check(H5D.vlen_reclaim(variableType, space, H5P.DEFAULT, (IntPtr)p));
                }
            }
        }

        measure("utf8.variable" + count + ".manual.write", () => RawWrite(empty), () => RawWrite(strings), () => { RawRead(); Verify(); });
        measure("utf8.variable" + count + ".manual.read", () => { RawWrite(strings); decoded = null; }, () => RawRead(), Verify);
#if NETFRAMEWORK
        measure("utf8.variable" + count + ".direct.read", () => { RawWrite(strings); decoded = null; }, () => RawRead(true), Verify);
        var slots = new IntPtr[count];
        measure("utf8.variable" + count + ".direct.transfer", () => RawWrite(strings), () =>
        {
            fixed (IntPtr* p = slots)
            {
                Check(Direct.Read(variable, variableType, 0, 0, 0, (IntPtr)p));
                Check(Direct.Reclaim(variableType, space, 0, (IntPtr)p));
            }
        }, () => { RawRead(true); Verify(); });
#endif
#if !OLD_RELEASE
        void Decode() => Check(H5D.read_utf8_strings(variable, out decoded));
        void Encode() => Check(H5D.write_utf8_strings(variable, strings));

        measure("utf8.variable" + count + ".helper.write", () => Check(H5D.write_utf8_strings(variable, empty)), Encode, () => { Decode(); Verify(); });
        measure("utf8.variable" + count + ".helper.read", () => { Encode(); decoded = null; }, Decode, Verify);
#endif
    }

    /// <summary>Uses the reference pointer operations to prepare and verify both measured directions.</summary>
    private void Transfers<T>(string name, T[] values, T[] result, Action<T[]> write, Action<T[]> read,
        Action measuredWrite, Action measuredRead, string writeSuffix = ".write")
    {
        var empty = new T[result.Length];
        // An unwritten fixture or skipped read must fail validation even after a successful warm-up.
        measure(name + writeSuffix, () => write(empty), measuredWrite, () => { read(result); Equal(values, result); });
        measure(name + ".read", () => { write(values); Array.Clear(result, 0, result.Length); }, measuredRead, () => Equal(values, result));
    }

    /// <summary>Checks the complete payload outside the timed interval.</summary>
    private static void Equal<T>(T[] expected, T[] actual)
    {
        if (actual == null || !expected.SequenceEqual(actual))
            throw new InvalidOperationException("The HDF5 transfer did not reproduce the input.");
    }

    /// <summary>Closes native identifiers in reverse creation order before releasing the file.</summary>
    public void Dispose()
    {
        while (cleanup.Count > 0) cleanup.Pop()();
    }
}
