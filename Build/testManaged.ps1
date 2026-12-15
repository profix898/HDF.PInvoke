#requires -Version 7.4

<#
.SYNOPSIS
Runs managed integration tests and isolated native-loader scenarios.
.DESCRIPTION
Requires staged native libraries and ABI results from buildNative.ps1. Loader
scenarios use separate processes because native handles live for the process lifetime.
.PARAMETER Rid
Runtime identifier for the current process architecture; defaults to the host.
.PARAMETER SkipBuild
Uses previously built tests and published loader binaries.
#>
param(
  [ValidateSet('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')][string]$Rid,
  [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
# Treat a failing native build or test process as a terminating PowerShell error.
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent

$arch = [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString().ToLowerInvariant()
$os = if ($IsWindows) { 'win' } elseif ($IsMacOS) { 'osx' } else { 'linux' }
if ($IsLinux -and [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier.StartsWith("linux-musl-")) {
  $os = "linux-musl"
}

if (-not $Rid) {
  $Rid = "$os-$arch"
}

if ($Rid -ne "$os-$arch") {
  throw 'Managed integration tests must run on the target architecture.'
}

$native = Join-Path $PSScriptRoot "Native/runtimes/$Rid/native"
$abi = Join-Path $PSScriptRoot "Native/interop/$Rid/abi-layout.txt"
if (-not (Test-Path "$native/build-info.json") -or -not (Test-Path $abi)) {
  throw 'Run Build/buildNative.ps1 first.'
}

if (-not $SkipBuild) {
  dotnet restore "$root/HDF.PInvoke.slnx" --locked-mode
  dotnet build "$root/HDF.PInvoke.slnx" -c Release --no-restore
  dotnet publish "$root/Tests/HDF.PInvoke.Smoke" -c Release --no-restore '-p:UseAppHost=false' -o "$PSScriptRoot/Artifacts/loader/$Rid"
}

$smoke = Join-Path $PSScriptRoot "Artifacts/loader/$Rid/HDF.PInvoke.Smoke.dll"
$working = Join-Path $PSScriptRoot "Artifacts/loader-work/$Rid"
$missing = Join-Path $working 'missing'
$invalid = Join-Path $working 'invalid'
$empty = Join-Path $working 'empty'
New-Item -ItemType Directory -Force $working, $missing, $invalid, $empty | Out-Null
$filename = if ($IsWindows) { 'hdf5.dll' } elseif ($IsMacOS) { 'libhdf5.dylib' } else { 'libhdf5.so' }
[IO.File]::WriteAllText((Join-Path $invalid $filename), 'not a native library')
[IO.File]::WriteAllBytes((Join-Path $empty $filename), [byte[]]::new(0))
$savedOverride = $env:HDF5_NATIVE_PATH
$savedBinding = $env:HDF5_EXPECTED_BINDING
$env:HDF5_EXPECTED_BINDING = 'modern'
try {
  $env:HDF5_NATIVE_PATH = $native
  dotnet @('test', "$root/Tests/HDF.PInvoke.Tests", '-c', 'Release', '--no-build', '--no-restore',
    '--logger', 'trx;LogFileName=managed.trx', '--results-directory', "$PSScriptRoot/Artifacts/tests/$Rid")
  $env:HDF5_NATIVE_PATH = $null
  Push-Location $working
  try {
    dotnet $smoke --auto $abi
    dotnet $smoke --globals-first $abi
    dotnet $smoke $native $abi
    dotnet $smoke --recover-loader
    dotnet $smoke --appcontext
    if ($IsWindows) { dotnet $smoke --conflicting-core $native }
    $shutdown = dotnet $smoke --implicit-close
    if ($shutdown -notcontains 'PASS: HDF5 closed during managed process exit') {
      throw 'HDF5 close callback did not run at process exit.'
    }

    dotnet $smoke --registered-close
    dotnet $smoke --context
    dotnet $smoke --global-state
    if ($env:HDF5_STRESS -eq '1') { dotnet $smoke --stress }
    dotnet $smoke --dont-atexit
    dotnet $smoke --late-dont-atexit
    dotnet $smoke --missing $missing
    dotnet $smoke --invalid $invalid
    dotnet $smoke --invalid $empty
    dotnet $smoke --incompatible "$PSScriptRoot/Native/interop/$Rid/incompatible/Release"
    dotnet $smoke --relative
    dotnet $smoke --configure-first
    dotnet $smoke --concurrent-first
    dotnet $smoke --missing-direct $missing
  } finally {
    Pop-Location
  }
} finally {
  $env:HDF5_NATIVE_PATH = $savedOverride
  $env:HDF5_EXPECTED_BINDING = $savedBinding
}
