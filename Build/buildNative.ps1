#requires -Version 7.4

<#
.SYNOPSIS
Builds and verifies the pinned native HDF5 libraries for the current host.
.DESCRIPTION
Runs the upstream suite and ABI probe before staging libraries, licenses and a
hash manifest. Use native-architecture tooling; this script does not cross-compile.
.PARAMETER Rid
Target runtime identifier. Defaults to the current host OS and architecture.
.PARAMETER Generator
CMake generator override. Unix builds default to Ninja.
.PARAMETER Toolset
Optional Visual Studio toolset selection, for example v143,version=14.44.
.PARAMETER BuildDirectory
Absolute native build directory. Prefer a Linux filesystem when running under WSL.
.PARAMETER TestExpressLevel
Upstream test iteration mode: 1 runs the full suite; 0 uses exhaustive iterations.
.PARAMETER Jobs
Maximum parallel build and test jobs (default 4).
.PARAMETER MaxGlibc
Highest glibc symbol version the glibc Linux libraries may require. Release packages need 2.28
or lower. Build/buildManylinux.sh provides the release toolchain.
#>
param(
  [ValidateSet('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')]
  [string]$Rid,
  [string]$Generator = '',
  [string]$Toolset = '',
  [string]$BuildDirectory = '',
  [ValidateSet(0, 1)][int]$TestExpressLevel = 1,
  [ValidateRange(1, 128)][int]$Jobs = 4,
  [version]$MaxGlibc = '2.28'
)

$ErrorActionPreference = 'Stop'
# Treat a failing native build or test process as a terminating PowerShell error.
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent

$architecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
$os = if ($IsWindows) { 'win' } elseif ($IsLinux) { 'linux' } elseif ($IsMacOS) { 'osx' } else { throw 'Unsupported OS' }
if ($IsLinux -and [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier.StartsWith("linux-musl-")) {
  $os = "linux-musl"
}

$hostRid = "$os-$architecture"
if (-not $Rid) {
  $Rid = $hostRid
}

if ($Rid -ne $hostRid -or [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString().ToLowerInvariant() -ne $architecture) {
  throw "Build and test with native-architecture PowerShell on a $Rid host (current host: $hostRid)."
}

if ($BuildDirectory -and -not [IO.Path]::IsPathFullyQualified($BuildDirectory)) {
  throw 'BuildDirectory must be absolute.'
}

$build = if ($BuildDirectory) { [IO.Path]::GetFullPath($BuildDirectory) } else { Join-Path $PSScriptRoot "Native/artifacts/$Rid/standalone" }
$install = Join-Path $PSScriptRoot "Native/install/$Rid"
$stage = Join-Path $PSScriptRoot "Native/runtimes/$Rid/native"
$interop = Join-Path $PSScriptRoot "Native/interop/$Rid"
$configure = @('-S', "$root/Native/hdf5", '-C', "$root/Native/HDF5Options.cmake", '-B', $build, '-DCMAKE_BUILD_TYPE=Release', "-DHDF_TEST_EXPRESS=$TestExpressLevel", "-DCMAKE_INSTALL_PREFIX=$install")

# Emit unversioned shared library names on Linux and macOS to avoid duplicate symlink copies and dual-SONAME loading.
if (-not $IsWindows) {
  $configure += '-DCMAKE_PLATFORM_NO_VERSIONED_SONAME=ON'
}

$consumer = @('-S', "$root/Native/Tests", '-B', $interop, '-DCMAKE_BUILD_TYPE=Release', "-DCMAKE_PREFIX_PATH=$install")
if ($IsWindows) {
  $cmakeArch = if ($architecture -eq 'arm64') { 'ARM64' } else { 'x64' }
  $configure += @('-A', $cmakeArch)
  $consumer += @('-A', $cmakeArch)
  if ($Toolset) {
    $configure += @('-T', $Toolset)
    $consumer += @('-T', $Toolset)
  }
} else {
  if (-not $Generator) {
    $Generator = 'Ninja'
  }
  if ($IsMacOS) {
    $macArch = 'arm64'
    $configure += @("-DCMAKE_OSX_ARCHITECTURES=$macArch", '-DCMAKE_OSX_DEPLOYMENT_TARGET=13.0')
    $consumer += @("-DCMAKE_OSX_ARCHITECTURES=$macArch", '-DCMAKE_OSX_DEPLOYMENT_TARGET=13.0')
  }
}

if ($Generator) {
  $configure += @('-G', $Generator)
  $consumer += @('-G', $Generator)
}

# Invalidate an earlier successful manifest before rebuilding or testing.
$manifestPath = Join-Path $stage 'build-info.json'
if (Test-Path -LiteralPath $manifestPath) {
  Remove-Item -LiteralPath $manifestPath -Force
}

cmake @configure
cmake --build $build --config Release --parallel "$Jobs"

# Windows checkouts may convert these text fixtures to CRLF. The upstream Unix
# palette parser counts the CR as data. Normalize only generated test copies.
if (-not $IsWindows) {
  foreach ($name in @('earth.pal', 'sepia.pal')) {
    $palette = Join-Path $build "hl/test/testfiles/$name"
    $text = [IO.File]::ReadAllText($palette)
    [IO.File]::WriteAllText($palette, $text.Replace("`r`n", "`n"), [Text.UTF8Encoding]::new($false))
  }
}

$testResults = Join-Path $PSScriptRoot "Artifacts/tests/$Rid"
New-Item -ItemType Directory -Force $testResults | Out-Null
ctest --test-dir $build -C Release --parallel "$Jobs" --output-on-failure '--no-tests=error' --output-junit "$testResults/native-upstream.xml"

# Remove only generated install/staging/probe trees to prevent stale libraries or CMake caches surviving upgrades.
$filterDir = Join-Path $PSScriptRoot "Native/runtimes/$Rid/filters"
foreach ($directory in @($install, $stage, $filterDir, $interop)) {
  $resolved = [IO.Path]::GetFullPath($directory)
  $allowed = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'Native')) + [IO.Path]::DirectorySeparatorChar
  if (-not $resolved.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Unsafe output path: $resolved"
  }
  if (Test-Path -LiteralPath $resolved) {
    Remove-Item -LiteralPath $resolved -Recurse -Force
  }
  New-Item -ItemType Directory -Force $resolved | Out-Null
}

cmake --install $build --config Release
$pattern = if ($IsWindows) { 'bin/*hdf5*.dll' } elseif ($IsMacOS) { 'lib/*hdf5*.dylib' } else { 'lib/*hdf5*.so*' }
$libraries = @(Get-ChildItem -Path (Join-Path $install $pattern) -File)
if ($libraries.Count -lt 2) {
  throw 'Expected both HDF5 core and high-level shared libraries.'
}

foreach ($library in $libraries) {

  if ($IsWindows) {
    [xml]$pins = Get-Content "$PSScriptRoot/HDF5.props"
    $info = $library.VersionInfo
    if ($info.FileVersion -ne "$($pins.Project.PropertyGroup.Hdf5Version).0" -or !$info.LegalCopyright) {
      throw "Invalid native version resource in $($library.Name)"
    }
  }

  # Materialize symlinks: artifact upload and NuGet must carry each SONAME alias as a file.
  [IO.File]::Copy($library.FullName, (Join-Path $stage $library.Name), $true)
}

cmake @consumer
cmake --build $interop --config Release --parallel "$Jobs"
ctest --test-dir $interop -C Release --output-on-failure '--no-tests=error'

# Stage the plugins separately so a core-only installation never loads or ships them.
$null = New-Item -ItemType Directory -Force $filterDir
$plugins = foreach ($codec in 'lzf', 'zstd') {
  $name = if ($IsWindows) { "H5Z$codec.dll" } elseif ($IsMacOS) { "libH5Z$codec.dylib" } else { "libH5Z$codec.so" }
  Copy-Item -LiteralPath "$interop/plugin/Release/$name" -Destination $filterDir -Force -PassThru
}
$plugins | ForEach-Object { "$((Get-FileHash $_.FullName).Hash.ToLowerInvariant())  $($_.Name)" } | Set-Content "$filterDir/sha256.txt"

# The newest versioned glibc symbol a library imports is the oldest glibc it can load on.
$glibc = $null
if ($Rid -in @('linux-x64', 'linux-arm64')) {
  $glibc = [version]'0.0'
  foreach ($library in ($libraries + $plugins)) {
    $versions = (env LC_ALL=C readelf --version-info --wide $library.FullName) -join "`n"
    # Reject unrecognized ABI tags before comparing complete numeric versions.
    $requirements = [regex]::Matches($versions, 'Name: GLIBC_(\S+)')
    if ($requirements.Count -eq 0) { throw "No glibc requirements found for $($library.Name)." }
    foreach ($match in $requirements) {
      $name = $match.Groups[1].Value
      if ($name -notmatch '^\d+\.\d+(?:\.\d+)?$') { throw "Unsupported glibc symbol requirement in $($library.Name): GLIBC_$name" }
      $required = [version]$name
      if ($required -gt $glibc) {
        $glibc = $required
      }
    }
  }
  if ($glibc -lt [version]'2.0' -or $glibc -gt $MaxGlibc) {
    throw "Native libraries require glibc $glibc; the baseline is $MaxGlibc. Use bash Build/buildManylinux.sh for a release build."
  }
}

[xml]$pins = Get-Content -LiteralPath "$PSScriptRoot/HDF5.props"
$zlibLicense = Get-ChildItem -Path "$build/_deps/hdf5_zlib-src/LICENSE*" -File | Select-Object -First 1
if (-not $zlibLicense) {
  throw 'Missing zlib redistribution license'
}

# Keep upstream notices intact in the single redistribution license.
$combined = (Get-Content "$root/LICENSE.txt" -Raw).Replace("`r", '')
foreach ($license in @("$root/Native/hdf5/LICENSE", $zlibLicense.FullName, "$build/_deps/szip-src/LICENSE.txt")) {
  $notice = (Get-Content -LiteralPath $license -Raw).Replace("`r", '').TrimEnd()
  if (-not $combined.Contains($notice)) {
    throw "Combined LICENSE.txt is missing the full notice from $license"
  }
}

Copy-Item -LiteralPath "$root/LICENSE.txt" -Destination "$root/Build/Native/runtimes/LICENSE.txt"
$manifest = [ordered]@{
  rid = $Rid
  hdf5Version = $pins.Project.PropertyGroup.Hdf5Version
  hdf5Revision = $pins.Project.PropertyGroup.Hdf5Revision
  zlibRevision = $pins.Project.PropertyGroup.ZlibRevision
  libaecRevision = $pins.Project.PropertyGroup.LibaecRevision
  configuration = 'Release'
  upstreamTests = @{ passed = $true; expressLevel = $TestExpressLevel }
  glibc = if ($glibc) {
    $glibc.ToString()
  } else {
    $null
  }
  features = Get-Content "$interop/native-features.json" -Raw | ConvertFrom-Json
  files = @($libraries | ForEach-Object { @{ name = $_.Name; sha256 = (Get-FileHash -LiteralPath (Join-Path $stage $_.Name) -Algorithm SHA256).Hash.ToLowerInvariant() } })
}

$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$stage/build-info.json" -Encoding utf8
Write-Information "Verified native runtime: $stage" -InformationAction Continue
