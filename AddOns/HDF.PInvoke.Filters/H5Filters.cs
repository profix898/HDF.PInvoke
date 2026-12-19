namespace HDF.PInvoke.Filters;

/// <summary>Registers the full set of packaged filters.</summary>
public static class H5Filters
{
    /// <summary>Registers both plugins in the active HDF5 instance. Repeat after H5.close().</summary>
    /// <returns>A nonnegative status on success or a negative status on the first failure. Earlier registrations remain active.</returns>
    public static int RegisterAll()
    {
        int status = Zstandard.Register();
        return status < 0 ? status : LZF.Register();
    }
}
