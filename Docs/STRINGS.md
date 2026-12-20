# UTF-8 strings in datasets and attributes

Use `H5D` for dataset values and `H5A` for attributes. Both expose the same variable-length string helpers. For example, a device description can be a scalar attribute, while the labels for a set of measurements can be a dataset of strings.

The examples assume `using System;` and `using HDF.PInvoke;`. See the [quick start](../README.md#quick-start) for package installation and file handles. Open the file with write access before creating objects or changing their values.

## Choose a transfer

| Data | Read | Write | Available on |
| --- | --- | --- | --- |
| One scalar string | `read_utf8_string(id, out var text)` | `write_utf8_string(id, text)` | Both targets |
| All elements as a managed array | `read_utf8_strings(id, out var labels)` | `write_utf8_strings(id, labels)` | Both targets |
| Existing array or slice | `read_utf8_strings(id, destination.AsSpan())` | `write_utf8_strings(id, source.AsSpan())` | .NET 8+ |
| UTF-8 bytes | `read_utf8_strings(id, visitor)` | `write_utf8_string(id, utf8)` for a scalar | .NET 8+ |

Choose the singular or plural method by **dataspace shape**. A scalar has one value and no dimensions. A vector of length one still has a dimension and needs the plural method. Plural methods also accept a scalar as one entry and a null dataspace as zero entries. They transfer the entire object in row-major order.

Check the returned status before inspecting an output. A negative value signals failure. After a successful read, `null` means a stored null string and `""` means a stored empty string. Use `value: null` to write a null scalar. A null element in a string array is valid, but the array itself must exist.

## Check the stored datatype

For a file created by another application, obtain the datatype with `H5D.get_type(dataset)` or `H5A.get_type(attribute)`. Check that `H5T.is_variable_str(type) > 0`. Close the returned type with `H5T.close` when done. The helpers support both `H5T.cset_t.UTF8` and `H5T.cset_t.ASCII`, the default for many C applications. ASCII objects accept only ASCII text, and other characters raise `ArgumentException`. Some applications store other encodings under an ASCII label. Reading such bytes succeeds only if they are valid UTF-8. A fixed-width character field or a dataset of individual bytes has a different layout. Use the corresponding raw I/O API and handle the file’s encoding and padding explicitly.

The string datatype describes the **value**. The encoding of an object or attribute name is a separate creation property.

## Creating a scalar UTF-8 attribute

`H5T.create_variable_utf8_string()` returns a new, caller-owned copy of `H5T.C_S1` configured with `H5T.VARIABLE` and `H5T.cset_t.UTF8`. A negative identifier signals failure. Reuse the datatype for multiple creations if needed, then close it once. The stored datatype remains part of each object.

This example adds a description to an existing writable dataset. It leaves the dataset open.

```csharp
long type = -1, space = -1, attribute = -1;
try
{
    type = H5T.create_variable_utf8_string();
    space = H5S.create(H5S.class_t.SCALAR);
    if (type < 0 || space < 0)
        throw new InvalidOperationException("Cannot create the string type or scalar dataspace.");

    attribute = H5A.create(dataset, "description", type, space);
    if (attribute < 0 || H5A.write_utf8_string(attribute, "Temperatur in °C") < 0)
        throw new InvalidOperationException("Cannot create or write the description.");

    if (H5A.read_utf8_string(attribute, out var description) < 0)
        throw new InvalidOperationException("Cannot read the description.");

    Console.WriteLine(description ?? "(null)");
}
finally
{
    if (attribute >= 0) H5A.close(attribute);
    if (space >= 0) H5S.close(space);
    if (type >= 0) H5T.close(type);
}
```

Use the same type and space with `H5D.create` for a scalar dataset, then call `H5D.write_utf8_string` and `H5D.read_utf8_string`. Both classes require a scalar dataspace for these calls. A vector of length one, an empty array or a null dataspace raises `ArgumentException`. Check the status even if the returned string is null. A successful read can return a stored null, while a negative status indicates native failure. The returned string is managed and requires no native cleanup.

## String arrays

This example creates a dataset named `labels` in an open, writable `file`. The string array overloads work with both managed targets. The example uses C# nullable annotations to make the distinction between null and empty entries visible.

```csharp
string?[] labels = { "東京", "", null };
long type = -1, space = -1, dataset = -1;
try
{
    type = H5T.create_variable_utf8_string();
    space = H5S.create_simple(1, new ulong[] { (ulong)labels.Length }, null);
    if (type < 0 || space < 0)
        throw new InvalidOperationException("Cannot create the string type or dataspace.");

    dataset = H5D.create(file, "labels", type, space);
    if (dataset < 0 || H5D.write_utf8_strings(dataset, labels) < 0)
        throw new InvalidOperationException("Cannot write the labels.");

    if (H5D.read_utf8_strings(dataset, out var saved) < 0 || saved is null)
        throw new InvalidOperationException("Cannot read the labels.");

    foreach (var label in saved)
        Console.WriteLine(label ?? "(null)");
}
finally
{
    if (dataset >= 0) H5D.close(dataset);
    if (space >= 0) H5S.close(space);
    if (type >= 0) H5T.close(type);
}
```

The example prints `東京`, a blank line and `(null)`. For an array attribute, pass its identifier to `H5A.write_utf8_strings` and `H5A.read_utf8_strings`. For a two-dimensional array with three columns, element `(row, column)` is at index `row * 3 + column`.

## Validation and memory ownership

A shape mismatch, incorrect buffer length or embedded NUL raises `ArgumentException`. Encoding is strict. Malformed UTF-16 input and invalid UTF-8 are rejected. Reading malformed stored bytes as text raises `DecoderFallbackException`. Attribute writes check file access first and return a negative status for a read-only file, preserving the cached value.

The managed read helpers own the native string buffers. Keep the returned strings or array as long as needed. The wrapper releases the temporary storage before returning, including when decoding throws. Keep the dataset or attribute open during the call, then close the identifiers you own.

Dataset reads use a private transfer property list to track native allocations independently of the output buffer. This allows cleanup after a failed read without walking partially written pointers. Attribute reads use HDF5’s default allocator and reclaim the buffer after a successful native read.

Overwriting a variable-length string dataset can cost more than the initial write because HDF5 must also reclaim the previous strings. For frequent bulk replacements, benchmark overwriting against creating a new dataset with representative data.

## UTF-8 spans and borrowed bytes on .NET 8+

`H5D` and `H5A` provide the same synchronous overloads. For a scalar, pass a `ReadOnlySpan<byte>` without a terminator. The wrapper validates UTF-8, rejects embedded NUL bytes and terminates a private copy without converting through UTF-16. An empty span stores an empty string. Use `value: null` to store a null string. This named argument also disambiguates a bare `null` on C# 12 and earlier compilers.

```csharp
if (H5A.write_utf8_string(attribute, "Temperatur in °C"u8) < 0)
    throw new InvalidOperationException("Cannot write the description.");
```

For a dataset containing three strings, the following calls use slices of existing arrays. Both spans must match the full element count. A slice selects part of the managed buffer, while the transfer covers the entire dataset. Decoding still creates individual strings. A decoding error can leave earlier destination slots populated.

```csharp
string?[] source = ["skip", "東京", "", null, "skip"];
string?[] destination = new string?[5];
if (H5D.write_utf8_strings(dataset, source.AsSpan(1, 3)) < 0 ||
    H5D.read_utf8_strings(dataset, destination.AsSpan(1, 3)) < 0)
    throw new InvalidOperationException("Cannot transfer the labels.");
```

Use a `Utf8StringVisitor` to process validated bytes directly, for example to count matches without decoding managed strings.

```csharp
long matches = 0;
int status = H5D.read_utf8_strings(dataset, (index, utf8, isNull) =>
{
    if (!isNull && utf8.SequenceEqual("東京"u8))
        matches++;
});

if (status < 0)
    throw new InvalidOperationException("Cannot read the labels.");
```

The visitor receives a zero-based row-major index and a borrowed span without the terminator. Null and empty strings both have zero bytes. Check `isNull` to distinguish them. Copy any bytes you need to retain before returning. Keep HDF5 open until the read returns so the wrapper can reclaim native memory. The native read completes before iteration begins, so memory usage still scales with the whole object. A visitor exception or invalid UTF-8 stops iteration and propagates after cleanup. Earlier callbacks may already have run.

## Native UTF-8 pointer tables

If your application already owns a contiguous table of pointers to NUL-terminated UTF-8 strings, pass the table directly to the typed write API. Each pointer must remain valid and stable throughout the synchronous call. A zero pointer represents null. An empty string needs a pointer to a zero byte. The wrapper checks buffer capacity but cannot validate the pointed-to memory, its encoding or its lifetime.

```csharp
static int WriteLabels(long dataset, ReadOnlySpan<nint> pointers)
{
    long type = H5T.create_variable_utf8_string();
    if (type < 0)
        return -1;

    try
    {
        return H5D.write<nint>(dataset, type, H5S.ALL, H5S.ALL, H5P.DEFAULT, pointers);
    }
    finally
    {
        H5T.close(type);
    }
}
```

In unsafe code, construct the span with `new ReadOnlySpan<nint>((void*)tableAddress, count)`. For attributes use `H5A.write<nint>(attribute, type, pointers)`. On .NET Standard 2.0 the raw `IntPtr` overloads accept the address of the table and require caller-side capacity checks. Writes leave ownership with the caller. For reads, prefer the visitor so the wrapper handles reclamation of native strings.
