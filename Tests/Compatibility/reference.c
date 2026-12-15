/* Build with h5cc reference.c -o reference. Pass "write" or "read" and a file path.
 * Each release writes the same logical records in its latest native format. */
#include <hdf5.h>
#include <stdio.h>
#include <string.h>

#define CHECK(expr) do { if ((expr) < 0) return 1; } while (0)

static int write_reference(const char *path)
{
    const hsize_t dims[] = {2, 3};
    const int values[] = {-3, 0, 5, 101, 1000, 65537};
    const char label[] = "sensor";
    hid_t access = H5Pcreate(H5P_FILE_ACCESS);
    CHECK(H5Pset_libver_bounds(access, H5F_LIBVER_LATEST, H5F_LIBVER_LATEST));
    hid_t file = H5Fcreate(path, H5F_ACC_TRUNC, H5P_DEFAULT, access);
    hid_t space = H5Screate_simple(2, dims, NULL);
    hid_t data = H5Dcreate2(file, "data", H5T_STD_I32BE, space, 0, 0, 0);
    CHECK(H5Dwrite(data, H5T_NATIVE_INT, H5S_ALL, H5S_ALL, 0, values));
    hid_t scalar = H5Screate(H5S_SCALAR);
    hid_t type = H5Tcopy(H5T_C_S1);
    CHECK(H5Tset_size(type, sizeof label));
    hid_t attr = H5Acreate2(data, "label", type, scalar, 0, 0);
    CHECK(H5Awrite(attr, type, label));
    CHECK(H5Aclose(attr));
    CHECK(H5Tclose(type));
    CHECK(H5Sclose(scalar));
    CHECK(H5Dclose(data));
    CHECK(H5Sclose(space));
    CHECK(H5Pclose(access));
    CHECK(H5Fclose(file));
    return 0;
}

static int read_reference(const char *path)
{
    const int expected[] = {-3, 0, 5, 101, 1000, 65537};
    int values[6] = {0};
    char label[7] = {0};
    hsize_t dims[2];
    hid_t file = H5Fopen(path, H5F_ACC_RDONLY, 0);
    hid_t data = H5Dopen2(file, "data", 0);
    hid_t space = H5Dget_space(data);
    if (H5Sget_simple_extent_ndims(space) != 2 || H5Sget_simple_extent_dims(space, dims, NULL) != 2 ||
        dims[0] != 2 || dims[1] != 3)
        return 1;
    CHECK(H5Dread(data, H5T_NATIVE_INT, H5S_ALL, H5S_ALL, 0, values));
    hid_t attr = H5Aopen(data, "label", 0);
    hid_t type = H5Tcopy(H5T_C_S1);
    hid_t scalar = H5Aget_space(attr);
    if (H5Sget_simple_extent_npoints(scalar) != 1)
        return 1;
    CHECK(H5Tset_size(type, sizeof label));
    CHECK(H5Aread(attr, type, label));
    CHECK(H5Sclose(scalar));
    CHECK(H5Tclose(type));
    CHECK(H5Aclose(attr));
    CHECK(H5Sclose(space));
    CHECK(H5Dclose(data));
    CHECK(H5Fclose(file));
    return memcmp(values, expected, sizeof values) || memcmp(label, "sensor", sizeof label);
}

int main(int argc, char **argv)
{
    if (argc != 3)
        return 2;
    printf("HDF5 %d.%d.%d %s %s\n", H5_VERS_MAJOR, H5_VERS_MINOR, H5_VERS_RELEASE, argv[1], argv[2]);
    if (strcmp(argv[1], "write") == 0)
        return write_reference(argv[2]);
    if (strcmp(argv[1], "read") == 0)
        return read_reference(argv[2]);
    return 2;
}
