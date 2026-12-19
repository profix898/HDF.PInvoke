namespace HDF.PInvoke.Filters;

/// <summary>Registers the bundled LZF plugin and configures HDF5 filter 32000.</summary>
public static class LZF
{
    private static readonly FilterPlugin Plugin = new(H5Z.filter_t.LZF, "lzf");

    /// <summary>Registers LZF for reading and writing. Repeat after H5.close().</summary>
    /// <remarks>The first registration replaces any existing filter with the same ID.</remarks>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    public static int Register() => Plugin.Register();

    /// <summary>Registers LZF and adds it to a chunked dataset. HDF5 can store incompressible chunks unfiltered.</summary>
    /// <param name="creationProperties">A dataset creation property list with chunking enabled.</param>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    public static int SetFilter(long creationProperties)
    {
        // LZF returns zero when a chunk cannot be compressed into its original size.
        return Plugin.Configure(creationProperties, H5Z.FLAG_OPTIONAL);
    }
}
