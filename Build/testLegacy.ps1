#requires -Version 7.4

<#
.SYNOPSIS
Runs shared tests and isolated loader scenarios against the .NET Standard assembly.
.PARAMETER Rid
The native runtime identifier for this host.
.PARAMETER SkipAbi
Skip header-derived layout checks when reusing previously validated native artifacts locally.
#>
param([Parameter(Mandatory)][string]$Rid, [switch]$SkipAbi)

$ErrorActionPreference = 'Stop'
# Treat a failing native build or test process as a terminating PowerShell error.
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent

$arch = [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString().ToLowerInvariant()
$os = if ($IsWindows) { 'win' } elseif ($IsMacOS) { 'osx' } else { 'linux' }
if ($IsLinux -and [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier.StartsWith('linux-musl-')) {
  $os = 'linux-musl'
}

if ($Rid -ne "$os-$arch") {
  throw 'Legacy integration tests must run on the target architecture.'
}

$native = Join-Path $PSScriptRoot "Native/runtimes/$Rid/native"
$publish = Join-Path $PSScriptRoot "Artifacts/legacy-loader/$Rid"
$abi = Join-Path $PSScriptRoot "Native/interop/$Rid/abi-layout.txt"
if (-not $SkipAbi -and -not (Test-Path $abi)) {
  throw 'Build the ABI probe first, or explicitly use -SkipAbi for local checks.'
}

# Test the compiler integration independently of the native runtime and wrapper tests.
dotnet @('test', "$root/Tests/BindingGenerator.Tests", '-c', 'Release', '-p:RestoreLockedMode=true',
  '--logger', 'trx;LogFileName=generator.trx', '--results-directory', "$PSScriptRoot/Artifacts/tests/$Rid")
$saved = $env:HDF5_NATIVE_PATH
$savedBinding = $env:HDF5_EXPECTED_BINDING
$env:HDF5_EXPECTED_BINDING = 'legacy'
try {
  $env:HDF5_NATIVE_PATH = $native
  dotnet @('test', "$root/Tests/HDF.PInvoke.Tests", '-c', 'Release', '-p:HdfLegacy=true', '-p:RestoreLockedMode=true',
    '--logger', 'trx;LogFileName=legacy.trx', '--results-directory', "$PSScriptRoot/Artifacts/tests/$Rid")

  if ($IsWindows -and $Rid -eq 'win-x64') {
    # Compile against each reference set and execute on the installed Framework runtime.
    foreach ($framework in 'net462', 'net472') {
      dotnet @('test', "$root/Tests/HDF.PInvoke.Tests", '-c', 'Release', '-p:HdfLegacy=true', "-p:HdfTestFramework=$framework", '-p:RestoreLockedMode=true',
        '--logger', "trx;LogFileName=$framework.trx", '--results-directory', "$PSScriptRoot/Artifacts/tests/$Rid")
    }
  }

  dotnet publish "$root/Tests/HDF.PInvoke.Smoke" -c Release '-p:HdfLegacy=true' '-p:RestoreLockedMode=true' '-p:UseAppHost=false' -o $publish
  $env:HDF5_NATIVE_PATH = $null
  $app = Join-Path $publish 'HDF.PInvoke.Smoke.dll'
  Push-Location ([IO.Path]::GetTempPath())
  try {
    foreach ($mode in @('--auto', '--globals-first', $native)) {
      $arguments = @($app, $mode)
      if (-not $SkipAbi) {
        $arguments += $abi
      }
      dotnet @arguments
    }
    if ($IsWindows) { dotnet $app --conflicting-core $native }
    dotnet $app --global-state
    if ($env:HDF5_STRESS -eq '1') { dotnet $app --stress }
    $shutdown = dotnet $app --implicit-close
    if ($shutdown -notcontains 'PASS: HDF5 closed during managed process exit') {
      throw 'HDF5 close callback did not run at process exit.'
    }

    foreach ($mode in @('--recover-loader', '--registered-close', '--context', '--dont-atexit', '--late-dont-atexit', '--relative', '--configure-first', '--concurrent-first')) {
      dotnet $app $mode
    }
    $missing = Join-Path $publish 'missing'
    New-Item -ItemType Directory -Force $missing | Out-Null
    dotnet $app --missing $missing
    dotnet $app --missing-direct $missing
    $filename = if ($IsWindows) { 'hdf5.dll' } elseif ($IsMacOS) { 'libhdf5.dylib' } else { 'libhdf5.so' }
    foreach ($kind in @('invalid', 'empty')) {
      $directory = Join-Path $publish $kind
      New-Item -ItemType Directory -Force $directory | Out-Null
      $contents = if ($kind -eq 'invalid') { 'invalid library' } else { '' }
      [IO.File]::WriteAllText((Join-Path $directory $filename), $contents)
      dotnet $app --invalid $directory
    }
    if (-not $SkipAbi) {
      dotnet $app --incompatible "$PSScriptRoot/Native/interop/$Rid/incompatible/Release"
    }
  } finally {
    Pop-Location
  }
} finally {
  $env:HDF5_NATIVE_PATH = $saved
  $env:HDF5_EXPECTED_BINDING = $savedBinding
}
