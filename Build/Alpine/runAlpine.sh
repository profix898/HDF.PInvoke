#!/usr/bin/env bash
# Run the musl build suite (build) or validate a staged NuGet package (consumer).
# JOBS controls native parallelism; REUSE_NATIVE=1 uses a previously verified runtime.
set -euo pipefail

phase=${1:-build}
if [[ $# -gt 1 || ($phase != build && $phase != consumer) ]]; then
  echo 'Usage: runAlpine.sh [build|consumer]' >&2
  exit 2
fi

root=$(cd "$(dirname "$0")/../.." && pwd)
# Install tools in the disposable SDK container, then run all checks without root privileges.
docker run --rm -i -v "$root:/src" -w /src \
  -e CI -e JOBS -e REUSE_NATIVE -e HDF5_STRESS -e DOTNET_CLI_HOME=/tmp/dotnet-home -e NUGET_PACKAGES=/tmp/nuget-packages \
  mcr.microsoft.com/dotnet/sdk:10.0.403-alpine3.24@sha256:5562fd626eec39f6f53218f9b7d7856ab7195d51d846568304fbe85071a3b6e6 \
  sh -seu -- "$(id -u)" "$(id -g)" "$phase" <<'SH'
apk add --no-cache bash build-base clang cmake git jq ninja su-exec zlib-dev

# Give .NET a passwd entry and use the caller's IDs for generated files.
uid=$1
gid=$2
if [ "$uid" -eq 0 ]; then
  uid=$(id -u app)
  gid=$(id -g app)
fi
if ! id -nu "$uid" >/dev/null 2>&1; then
  group=$(awk -F: -v gid="$gid" '$3 == gid { print $1; exit }' /etc/group)
  if [ -z "$group" ]; then
    group=builder
    addgroup -g "$gid" "$group"
  fi
  adduser -D -u "$uid" -G "$group" builder
fi

HOME=$(awk -F: -v uid="$uid" '$3 == uid { print $6; exit }' /etc/passwd)
export HOME
exec su-exec "$uid:$gid" bash Build/Alpine/runChecks.sh "$3"
SH
