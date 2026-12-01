#!/usr/bin/env bash
# Build the glibc release libraries with the GCC toolchain supplied by PyPA.
set -euo pipefail

arch=$(uname -m)
# Both digests are from 2026.10.26-1. The x86_64 digest matches the HDF5 2.3.0 release workflow.
case "$arch" in
  x86_64) digest=e0adf18521ad35192df733a6c62d35df7801957d24e0470238aacecfab2188a3 ;;
  aarch64) digest=a3e02308c822fb6ce0d12248b0c941817ba5e1a1bc9e7bb5929f29c50eaa40a9 ;;
  *)
    echo "Unsupported manylinux architecture: $arch" >&2
    exit 1
    ;;
esac

root=$(cd "$(dirname "$0")/.." && pwd)
# Keep the build driver on the host. CMake, GCC and CTest run against the pinned glibc baseline.
export HDF_BUILD_ROOT="$root"
export HDF_BUILD_IMAGE="quay.io/pypa/manylinux_2_28_${arch}@sha256:${digest}"
tools=$(mktemp -d)
trap 'rm -rf -- "$tools"' EXIT

# Use identical absolute paths on both sides so the shared driver can stage the tested files.
cat >"$tools/cmake" <<'SH'
#!/usr/bin/env bash
exec docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$HDF_BUILD_ROOT:$HDF_BUILD_ROOT" -w "$HDF_BUILD_ROOT" \
  "$HDF_BUILD_IMAGE" "${0##*/}" "$@"
SH
chmod +x "$tools/cmake"
ln -s cmake "$tools/ctest"

PATH="$tools:$PATH" pwsh -NoLogo -NoProfile -File "$root/Build/buildNative.ps1" \
  -Generator 'Unix Makefiles' -BuildDirectory "$root/Build/Native/artifacts/manylinux-$arch" -Jobs "${JOBS:-4}"
