#include "hdf5.h"

/* Let the platform's C compiler handle the variadic ABI and treat user text literally. */
H5_DLL herr_t HDFPinvoke_push_message(hid_t stack, const char *file, const char *func, unsigned line,
                                      hid_t cls, hid_t major, hid_t minor, const char *message);

herr_t
HDFPinvoke_push_message(hid_t stack, const char *file, const char *func, unsigned line,
                        hid_t cls, hid_t major, hid_t minor, const char *message)
{
    return H5Epush2(stack, file, func, line, cls, major, minor, "%s", message);
}
