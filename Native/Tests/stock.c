/* Minimal external core for the no-adapter loader scenario. */
#include <stdint.h>

#if defined(_WIN32)
#define EXPORT __declspec(dllexport)
#else
#define EXPORT __attribute__((visibility("default")))
#endif

EXPORT int H5get_libversion(unsigned *major, unsigned *minor, unsigned *release)
{
    *major = 2;
    *minor = 3;
    *release = 0;
    return 0;
}

EXPORT int H5open(void)
{
    return 0;
}

EXPORT int H5Eclear2(int64_t stack)
{
    return stack == 0 ? 0 : -1;
}
