#!/usr/bin/env bash
# In-container build and package checks. Launch with bash Build/Alpine/runAlpine.sh on the host.
set -euo pipefail

root=$(cd "$(dirname "$0")/../.." && pwd)
cd "$root"

case "$(uname -m)" in
  x86_64) arch=x64 ;;
  aarch64) arch=arm64 ;;
  *)
    echo 'Unsupported architecture' >&2
    exit 1
    ;;
esac
[[ -f /etc/alpine-release ]] || {
  echo 'Run inside the Alpine image.' >&2
  exit 1
}

rid="linux-musl-$arch"
phase=${1:-build}
jobs=${JOBS:-4}
[[ "$jobs" =~ ^[1-9][0-9]*$ ]] || {
  echo 'JOBS must be positive' >&2
  exit 1
}

unset HDF5_NATIVE_PATH DOTNET_ROLL_FORWARD HDF5_EXPECTED_RUNTIME_MAJOR
export HDF5_EXPECTED_RID="$rid"

work=$(mktemp -d /tmp/hdf5-musl.XXXXXX)
mkdir -p "$work/tmp"
export TMPDIR="$work/tmp"
results="$root/Build/Artifacts/tests/$rid"
mkdir -p "$results"

cleanup() {
  if [[ -d "$work/build/Testing/Temporary" ]]; then
    mkdir -p "$results/native-logs"
    cp -a "$work/build/Testing/Temporary/." "$results/native-logs/"
  fi
  # work is created by mktemp above, never supplied by the caller.
  chmod -R u+w "$work"
  rm -rf -- "$work"
}

trap cleanup EXIT

# Read a pinned dependency value for the native build manifest.
readPinnedProperty() { sed -n "s:.*<$1>\(.*\)</$1>.*:\1:p" "$2" | tr -d '\r'; }

if [[ "$phase" == consumer ]]; then
  version=$(DOTNET_NOLOGO=true dotnet msbuild Sources/HDF.PInvoke/HDF.PInvoke.csproj -nologo -getProperty:PackageVersion)

  # Container mount is fixed at /src, so no arbitrary XML path interpolation.
  cat >"$work/NuGet.Config" <<'EOF'
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="/src/Build/Artifacts/packages" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="HDF.PInvoke" /><package pattern="HDF.PInvoke.Filters" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
EOF

  for variant in net8.0 net10.0 legacy; do
    dir="$work/src-$variant"
    mkdir -p "$dir"
    framework=$variant
    reference="<PackageReference Include=\"HDF.PInvoke\" Version=\"[$version]\" />"
    export HDF5_EXPECTED_BINDING=modern
    self_contained=false
    if [[ "$variant" == net8.0 ]]; then
      self_contained=true
    fi
    if [[ "$variant" == legacy ]]; then
      framework=net10.0
      export HDF5_EXPECTED_BINDING=legacy
      reference="<PackageReference Include=\"HDF.PInvoke\" Version=\"[$version]\" GeneratePathProperty=\"true\" ExcludeAssets=\"compile;runtime\" /><Reference Include=\"HDF.PInvoke\"><HintPath>\$(PkgHDF_PInvoke)/lib/netstandard2.0/HDF.PInvoke.dll</HintPath></Reference>"
    fi
    cat >"$dir/Consumer.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <AssemblySearchPaths>{HintPathFromItem};{RawFileName}</AssemblySearchPaths>
    <TargetFramework>$framework</TargetFramework>
    <SelfContained>$self_contained</SelfContained>
    <OutputType>Exe</OutputType>
    <UseAppHost>$self_contained</UseAppHost>
  </PropertyGroup>
  <ItemGroup>$reference</ItemGroup>
</Project>
EOF
    cp "$root"/Tests/HDF.PInvoke.LoaderTests/{Program.cs,LoaderScenarios.cs,LoaderRecovery.cs} "$dir/"
    cp "$work/NuGet.Config" "$dir/NuGet.Config"
    cd "$dir"
    dotnet restore Consumer.csproj -r "$rid" --packages "$work/packages"
    dotnet publish Consumer.csproj -c Release -r "$rid" --self-contained "$self_contained" --no-restore -o "$work/$variant"

    if [[ -n $(find "$work/$variant" -name build-info.json -print -quit) ]]; then
      echo 'Package manifest leaked into publish output.' >&2
      exit 1
    fi

    [[ -s "$work/$variant/libhdf5.so" && -s "$work/$variant/libhdf5_hl.so" ]]
    chmod -R a-w "$work/$variant"
    cd /tmp
    consumer=(dotnet "$work/$variant/Consumer.dll")
    if [[ "$self_contained" == true ]]; then
      consumer=(env HDF5_EXPECTED_RUNTIME_MAJOR=8 "$work/$variant/Consumer")
    fi
    for mode in --auto --recover-loader --recover-typed --registered-close --context --dont-atexit --late-dont-atexit --configure-first --concurrent-first; do
      "${consumer[@]}" "$mode"
    done
    "${consumer[@]}" --implicit-close | grep -Fx "PASS: HDF5 closed during managed process exit"
  done

  unset HDF5_EXPECTED_BINDING
  for scenario in net8.0-Aot net10.0-Aot net10.0-SideBySide net10.0-Extract; do
    framework=${scenario%-*}
    layout=${scenario##*-}
    properties="<PublishAot>true</PublishAot>"
    if [[ "$layout" != Aot ]]; then
      extract=false
      [[ "$layout" != Extract ]] || extract=true
      properties="<PublishSingleFile>true</PublishSingleFile><PublishTrimmed>true</PublishTrimmed><TrimMode>full</TrimMode><SelfContained>true</SelfContained><IncludeNativeLibrariesForSelfExtract>$extract</IncludeNativeLibrariesForSelfExtract><DefineConstants>\$(DefineConstants);BUNDLED_JIT</DefineConstants>"
    fi
    aot_dir="$work/src-$scenario"
    aot_out="$work/$scenario"
    mkdir -p "$aot_dir/BridgeLib"
    cat >"$aot_dir/BridgeLib/BridgeLib.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>latest</LangVersion>
  </PropertyGroup>
  <ItemGroup><PackageReference Include="HDF.PInvoke" Version="[$version]" /></ItemGroup>
</Project>
EOF
    cp "$root/Tests/PackageConsumers/TransitiveBridge.cs" "$aot_dir/BridgeLib/TransitiveBridge.cs"
    cat >"$aot_dir/Consumer.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$framework</TargetFramework>
    <OutputType>Exe</OutputType>
    $properties
    <LangVersion>$(if [[ "$framework" == net8.0 ]]; then echo 12.0; else echo 13.0; fi)</LangVersion>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <Compile Remove="BridgeLib/**/*.cs" />
    <ProjectReference Include="BridgeLib/BridgeLib.csproj" />
  </ItemGroup>
</Project>
EOF
    cp "$root/Tests/PackageConsumers/AotProgram.cs" "$aot_dir/Program.cs"
    cp "$root/Tests/HDF.PInvoke.LoaderTests/LoaderRecovery.cs" "$aot_dir/"
    cp "$work/NuGet.Config" "$aot_dir/NuGet.Config"
    cd "$aot_dir"
    dotnet restore Consumer.csproj -r "$rid" --packages "$work/packages"
    dotnet publish Consumer.csproj -c Release -r "$rid" --no-restore -o "$aot_out"

    if [[ -n $(find "$aot_out" -name build-info.json -print -quit) ]]; then
      echo "Package manifest leaked into $scenario publish output." >&2
      exit 1
    fi

    for library in libhdf5.so libhdf5_hl.so; do
      path=$(find "$aot_out" -name "$library" -print -quit)
      if [[ "$layout" == Extract && -n "$path" || "$layout" != Extract && ! -s "$aot_out/$library" ]]; then
        echo "Unexpected $library layout for $scenario." >&2
        exit 1
      fi
    done
    chmod -R a-w "$aot_out"
    cd /tmp
    "$aot_out/Consumer"
    "$aot_out/Consumer" --implicit-close | grep -Fx "PASS: HDF5 closed during managed process exit"
    for mode in --dont-atexit --recover-loader --configure-first --missing-direct --registered-close; do
      if [[ "$layout" == Extract && "$mode" == --configure-first ]]; then continue; fi
      "$aot_out/Consumer" "$mode"
    done
  done

  # Verify that a Filters-only install restores the core and uses the musl plugins beside it.
  for variant in net8.0 modern legacy aot; do
    dir="$work/filters-$variant"
    mkdir -p "$dir"
    cp "$root"/Tests/PackageConsumers/Filters/{Consumer.csproj,Program.cs} "$dir/"
    options=("-p:FilterVersion=$version" "-p:RestorePackagesPath=$work/packages" "-p:RestoreConfigFile=$work/NuGet.Config")
    if [[ "$variant" == net8.0 ]]; then options+=(-p:FilterFramework=net8.0 -p:LangVersion=12.0 --self-contained); fi
    if [[ "$variant" == legacy ]]; then options+=(-p:LegacyFilters=true); fi
    if [[ "$variant" == aot ]]; then options+=(-p:PublishAot=true -p:DefineConstants=NATIVE_AOT); fi
    dotnet publish "$dir/Consumer.csproj" -c Release -r "$rid" -o "$dir/out" "${options[@]}"
    chmod -R a-w "$dir/out"
    if [[ "$variant" == aot || "$variant" == net8.0 ]]; then
      "$dir/out/Consumer"
    else
      dotnet "$dir/out/Consumer.dll"
    fi
  done
  exit 0
fi
[[ "$phase" == build ]] || {
  echo 'Usage: runChecks.sh [build|consumer]' >&2
  exit 1
}

build="$work/build"
install="$work/install"
stage="$root/Build/Native/runtimes/$rid/native"
interop="$root/Build/Native/interop/$rid"
filters="$root/Build/Native/runtimes/$rid/filters"

# Verify both core libraries before reusing a cached native build.
verifyCachedCore() {
  local manifest="$stage/build-info.json"
  jq -e --arg rid "$rid" --arg revision "$(readPinnedProperty Hdf5Revision Build/HDF5.props)" '
    .rid == $rid and .hdf5Revision == $revision and .configuration == "Release" and
    .upstreamTests.passed == true and (.upstreamTests.expressLevel == 0 or .upstreamTests.expressLevel == 1) and
    ([.files[].name] | sort) == ["libhdf5.so", "libhdf5_hl.so"] and
    all(.files[]; .sha256 | test("^[0-9a-f]{64}$"))
  ' "$manifest" >/dev/null &&
    (cd "$stage" && jq -r '.files[] | "\(.sha256)  \(.name)"' "$manifest" | sha256sum -c -)
}

# CI restores a verified runtime from its cache while the native inputs are unchanged.
if [[ "${REUSE_NATIVE:-0}" == 1 && -s "$stage/build-info.json" && -s "$interop/abi-layout.txt" && -s "$interop/native-features.json" &&
      -s "$filters/sha256.txt" && $(wc -l <"$filters/sha256.txt") == 2 ]] &&
    verifyCachedCore && (cd "$filters" && sha256sum -c sha256.txt); then
  echo "Reusing verified native runtime: $stage"
else
  mkdir -p "$stage"
  rm -f "$stage/build-info.json"
  # Use one core filename so musl cannot load separate copies through SONAME aliases.
  cmake -S Native/hdf5 -C Native/HDF5Options.cmake -B "$build" -G Ninja \
    -DCMAKE_BUILD_TYPE=Release -DHDF_TEST_EXPRESS=1 -DCMAKE_INSTALL_PREFIX="$install" \
    -DCMAKE_PLATFORM_NO_VERSIONED_SONAME=ON

  cmake --build "$build" --parallel "$jobs"
  for palette in earth.pal sepia.pal; do
    sed -i 's/\r$//' "$build/hl/test/testfiles/$palette"
  done
  ctest --test-dir "$build" -C Release --parallel "$jobs" --output-on-failure --no-tests=error \
    --output-junit "$results/native-upstream.xml"

  cmake --install "$build" --config Release
  # Clear both generated staging directories to avoid shipping stale plugins.
  rm -rf -- "$stage" "$filters"
  mkdir -p "$stage"
  cp -L "$install"/lib/*hdf5*.so* "$stage/"
  [[ -s "$stage/libhdf5.so" && -s "$stage/libhdf5_hl.so" ]]

  # The previous run's temporary installation no longer exists.
  cmake --fresh -S Native/Tests -B "$interop" -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_PREFIX_PATH="$install"

  cmake --build "$interop" --parallel "$jobs"
  ctest --test-dir "$interop" --output-on-failure --no-tests=error
  mkdir -p "$filters"
  cp "$interop/plugin/Release/"libH5Z{lzf,zstd}.so "$filters/"
  (cd "$filters" && sha256sum libH5Z{lzf,zstd}.so >sha256.txt)
  # Keep upstream notices intact in the single redistribution license.
  combined=$(tr -d '\r' <LICENSE.txt)
  for license in Native/hdf5/LICENSE "$build/_deps/hdf5_zlib-src/LICENSE" "$build/_deps/szip-src/LICENSE.txt"; do
    notice=$(tr -d '\r' <"$license")
    [[ "$combined" == *"$notice"* ]] || {
      echo "Combined LICENSE.txt is missing the full notice from $license" >&2
      exit 1
    }
  done
  cp LICENSE.txt "$root/Build/Native/runtimes/LICENSE.txt"
  files='[]'
  for library in "$stage"/*.so*; do
    hash=$(sha256sum "$library" | cut -d' ' -f1)
    files=$(jq --arg name "${library##*/}" --arg hash "$hash" '. + [{name:$name,sha256:$hash}]' <<<"$files")
  done
  jq -n --arg rid "$rid" --arg version "$(readPinnedProperty Hdf5Version Build/HDF5.props)" \
    --arg revision "$(readPinnedProperty Hdf5Revision Build/HDF5.props)" --arg zlib "$(readPinnedProperty ZlibRevision Build/HDF5.props)" \
    --arg libaec "$(readPinnedProperty LibaecRevision Build/HDF5.props)" \
    --argjson files "$files" --slurpfile features "$interop/native-features.json" \
    '{rid:$rid,hdf5Version:$version,hdf5Revision:$revision,zlibRevision:$zlib,libaecRevision:$libaec,configuration:"Release",
          upstreamTests:{passed:true,expressLevel:1},
          features:$features[0],files:$files}' >"$stage/build-info.json"
fi

# Compiler-hosted generation has its own tests and needs no native HDF5 initialization.
dotnet test Tests/BindingGenerator.Tests -c Release -p:RestoreLockedMode=true \
  --logger 'trx;LogFileName=generator.trx' --results-directory "$results"

for legacy in false true; do
  # Assert that each test process uses the intended managed asset.
  if [[ "$legacy" == true ]]; then
    export HDF5_EXPECTED_BINDING=legacy
  else
    export HDF5_EXPECTED_BINDING=modern
  fi
  cd "$root"
  dotnet restore HDF.PInvoke.slnx --locked-mode -p:HdfLegacy="$legacy"
  dotnet build HDF.PInvoke.slnx -c Release --no-restore -p:HdfLegacy="$legacy" -p:RequiredNativeRids="$rid"
  HDF5_NATIVE_PATH="$stage" dotnet test Tests/HDF.PInvoke.Tests -c Release --no-build --no-restore -p:HdfLegacy="$legacy" \
    --logger "trx;LogFileName=managed-legacy-$legacy.trx" --results-directory "$results"
  publish="$root/Build/Artifacts/loader/$rid/$legacy"
  dotnet publish Tests/HDF.PInvoke.LoaderTests -c Release --no-restore -p:HdfLegacy="$legacy" -p:UseAppHost=false -p:RequiredNativeRids="$rid" -o "$publish"
  loader="$publish/HDF.PInvoke.LoaderTests.dll"
  abi="$interop/abi-layout.txt"
  cd "$work"
  for mode in --auto --globals-first "$stage"; do
    dotnet "$loader" "$mode" "$abi"
  done
  dotnet "$loader" --global-state
  if [[ "${HDF5_STRESS:-0}" == 1 ]]; then
    dotnet "$loader" --stress
  fi
  dotnet "$loader" --implicit-close | grep -Fx "PASS: HDF5 closed during managed process exit"
  for mode in --recover-loader --recover-typed --registered-close --appcontext --context --relative --dont-atexit --late-dont-atexit --configure-first --concurrent-first; do
    dotnet "$loader" "$mode"
  done
  mkdir -p missing invalid empty
  printf 'invalid ELF' >invalid/libhdf5.so
  : >empty/libhdf5.so
  dotnet "$loader" --missing "$work/missing"
  dotnet "$loader" --missing-direct "$work/missing"
  dotnet "$loader" --invalid "$work/invalid"
  dotnet "$loader" --invalid "$work/empty"
  dotnet "$loader" --incompatible "$interop/incompatible/Release"
  dotnet "$loader" --stock "$interop/stock/Release"
done
