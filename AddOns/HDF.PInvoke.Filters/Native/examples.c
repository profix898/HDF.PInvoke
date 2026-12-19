/* Verify independent files from the HDF Group using native plugin discovery. */
#include <hdf5.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

/* The HDF Group examples use a ramp for Zstandard and a multiplication table otherwise. */
static int check_table(hid_t file, int ramp)
{
    hid_t dataset = H5Dopen2(file, "DS1", H5P_DEFAULT);
    hid_t space = H5Dget_space(dataset);
    int count = ramp ? 2 * 512 * 1024 : 32 * 64;
    int *data = malloc(count * sizeof(int));
    int ok = data && H5Sget_simple_extent_npoints(space) == count &&
             H5Dread(dataset, H5T_NATIVE_INT, H5S_ALL, H5S_ALL, H5P_DEFAULT, data) >= 0;
    for (int i = 0; ok && i < count; ++i)
        ok = data[i] == (ramp ? i % 256 : (i / 64 - 1) * (i % 64));

    free(data);
    H5Sclose(space);
    H5Dclose(dataset);
    return ok;
}

int main(int argc, char **argv)
{
    if (argc != 3)
        return 1;
    hid_t file = H5Fopen(argv[2], H5F_ACC_RDONLY, H5P_DEFAULT);
    if (file < 0)
        return 1;
    int ok = check_table(file, !strcmp(argv[1], "zstd"));
    return H5Fclose(file) < 0 || !ok;
}
