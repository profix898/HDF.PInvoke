using System;

namespace HDF.PInvoke.Filters;

/// <summary>Registers the bundled Zstandard plugin and configures HDF5 filter 32015.</summary>
public static class Zstandard
{
    private static readonly FilterPlugin Plugin = new(H5Z.filter_t.ZSTD, "zstd", H5Z.CLASS_T_VERS_3);

    /// <summary>Registers Zstandard for reading and writing. Repeat after H5.close().</summary>
    /// <remarks>The first registration replaces any existing filter with the same ID.</remarks>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    public static int Register() => Plugin.Register();

    /// <summary>Registers Zstandard and adds it as a mandatory filter on a chunked dataset creation property list.</summary>
    /// <param name="creationProperties">A dataset creation property list with chunking enabled.</param>
    /// <param name="level">Zstandard compression level. Zero selects the library default. Negative levels favor speed.</param>
    /// <returns>A nonnegative status on success or a negative status on HDF5 failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The level is outside the supported range of -131072 through 22.</exception>
    public static int SetFilter(long creationProperties, int level = 3)
    {
        if (level < -131072 || level > 22) throw new ArgumentOutOfRangeException(nameof(level));

        // HDF5 stores signed levels in an unsigned client-data slot.
        return Plugin.Configure(creationProperties, H5Z.FLAG_MANDATORY, unchecked((uint)level));
    }
}
