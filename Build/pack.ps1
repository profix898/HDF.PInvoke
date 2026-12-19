#requires -Version 7.4

<#
.SYNOPSIS
Validates native artifacts and creates the HDF.PInvoke NuGet package.
.DESCRIPTION
Checks source pins, successful upstream test records, hashes and licenses before
packing. Release packages require every supported runtime by default.
.PARAMETER RequiredRids
Required runtime identifiers. Override only for local, partial-package validation.
#>
param([string[]]$RequiredRids = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64'))

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

if ($RequiredRids.Count -eq 0 -or @($RequiredRids | Select-Object -Unique).Count -ne $RequiredRids.Count) {
  throw 'Expected a nonempty, unique RID set.'
}

$root = Split-Path $PSScriptRoot -Parent
[xml]$pins = Get-Content "$PSScriptRoot/HDF5.props"
foreach ($rid in $RequiredRids) {
  if ($rid -cnotin @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')) {
    throw "Unsupported RID: $rid"
  }

  $dir = Join-Path $PSScriptRoot "Native/runtimes/$rid/native"
  $manifest = Get-Content "$dir/build-info.json" -Raw | ConvertFrom-Json
  if ($manifest.rid -cne $rid -or $manifest.hdf5Version -cne $pins.Project.PropertyGroup.Hdf5Version -or
    $manifest.hdf5Revision -ne $pins.Project.PropertyGroup.Hdf5Revision -or
    $manifest.zlibRevision -ne $pins.Project.PropertyGroup.ZlibRevision -or
    $manifest.libaecRevision -ne $pins.Project.PropertyGroup.LibaecRevision) {
    throw "Wrong native source revision for $rid"
  }
  $level = $manifest.upstreamTests.expressLevel
  if ($manifest.configuration -cne 'Release' -or ![object]::Equals($manifest.upstreamTests.passed, $true) -or
      ($level -isnot [long] -and $level -isnot [int]) -or $level -notin @(0, 1)) {
    throw "Native upstream suite has not passed in full or exhaustive mode for $rid; rebuild the runtime."
  }
  if ($rid -in @('linux-x64', 'linux-arm64') -and (-not $manifest.glibc -or [version]$manifest.glibc -lt [version]'2.0' -or [version]$manifest.glibc -gt [version]'2.28')) {
    throw "Native runtime $rid was not built against the glibc 2.28 baseline; rebuild it with bash Build/buildManylinux.sh."
  }

  $names = if ($rid.StartsWith('win-')) { @('hdf5.dll', 'hdf5_hl.dll') }
  elseif ($rid.StartsWith('linux-')) { @('libhdf5.so', 'libhdf5_hl.so') }
  else { @('libhdf5.dylib', 'libhdf5_hl.dylib') }
  if (@($manifest.files).Count -ne $names.Count) { throw "Expected exactly two native libraries for $rid." }
  foreach ($name in $names) {
    if ($name -cnotin $manifest.files.name -or (Get-Item "$dir/$name").Length -eq 0) {
      throw "Missing or empty $rid/$name"
    }
  }
  foreach ($file in $manifest.files) {
    if ($file.name -notin $names) {
      throw "Unexpected native file $rid/$($file.name); rebuild the runtime with unversioned library names."
    }
    if ((Get-FileHash "$dir/$($file.name)" -Algorithm SHA256).Hash -ne $file.sha256) {
      throw "Native hash mismatch: $rid/$($file.name)"
    }
  }
}

$ridProperty = $RequiredRids -join '%3B'
dotnet pack "$root/Sources/HDF.PInvoke/HDF.PInvoke.csproj" -c Release -o "$PSScriptRoot/Artifacts/packages" '-p:RestoreLockedMode=true' "-p:RequiredNativeRids=$ridProperty"

$version = dotnet msbuild "$root/Sources/HDF.PInvoke/HDF.PInvoke.csproj" -nologo -getProperty:PackageVersion | Select-Object -Last 1

$package = "$PSScriptRoot/Artifacts/packages/HDF.PInvoke.$version.nupkg"
& "$PSScriptRoot/validatePack.ps1" -Package $package -RequiredRids $RequiredRids

# Keep the filters optional at restore time and verify them independently of the core assets.
dotnet pack "$root/AddOns/HDF.PInvoke.Filters/HDF.PInvoke.Filters.csproj" -c Release -o "$PSScriptRoot/Artifacts/packages" '-p:RestoreLockedMode=true' "-p:RequiredNativeRids=$ridProperty"
& "$PSScriptRoot/validatePack.ps1" -Filters -Package "$PSScriptRoot/Artifacts/packages/HDF.PInvoke.Filters.$version.nupkg" -RequiredRids $RequiredRids
