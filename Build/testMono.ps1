#requires -Version 7.4

<#
.SYNOPSIS
Runs the .NET Framework-targeted integration suite on Linux Mono against the legacy wrapper.
.PARAMETER TestPlatformDirectory
Extracted Microsoft.TestPlatform NuGet package containing the net462 vstest.console.exe runner.
.PARAMETER Wsl
Build on Windows and execute the tests in the default WSL distribution.
.PARAMETER SkipBuild
Reuse the Release net462 and net472 test assemblies from a previous legacy build.
#>
param(
  [Parameter(Mandatory)][string]$TestPlatformDirectory,
  [switch]$Wsl,
  [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
# Treat a failing native build or test process as a terminating PowerShell error.
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent

# Mono receives Linux paths even when the test assembly was built on Windows.
function ConvertTo-LinuxPath([string]$Path) {
  $absolute = [IO.Path]::GetFullPath($Path)
  if (-not $Wsl) {
    return $absolute
  }
  $converted = & wsl --exec wslpath -a $absolute

  return $converted.Trim()
}

if ($Wsl -and -not $IsWindows) {
  throw '-Wsl requires a Windows host.'
}

if (-not $Wsl -and -not $IsLinux) {
  throw 'Run on Linux or use -Wsl from Windows.'
}

$architecture = if ($Wsl) { & wsl --exec uname -m } else { & uname -m }
if ($architecture.Trim() -ne 'x86_64') {
  throw 'This validation currently targets Linux x64 Mono.'
}

$runner = @(Get-ChildItem -LiteralPath $TestPlatformDirectory -Filter vstest.console.exe -Recurse |
    Where-Object { $_.FullName -match '[/\\]net462[/\\]' })
if ($runner.Count -ne 1) {
  throw 'Expected exactly one net462 vstest.console.exe in the extracted test-platform package.'
}

$native = Join-Path $PSScriptRoot 'Native/runtimes/linux-x64/native'
if (-not (Test-Path "$native/libhdf5.so") -or -not (Test-Path "$native/libhdf5_hl.so")) {
  throw 'Stage Linux x64 native libraries first.'
}

$results = Join-Path $PSScriptRoot 'Artifacts/tests/linux-x64-mono'
New-Item -ItemType Directory -Force $results | Out-Null

foreach ($framework in 'net462', 'net472') {
  if (-not $SkipBuild) {
    dotnet build "$root/Tests/HDF.PInvoke.Tests" -c Release '-p:HdfLegacy=true' "-p:HdfTestFramework=$framework" '-p:RestoreLockedMode=true'
  }

  $assembly = Join-Path $root "Tests/HDF.PInvoke.Tests/bin/legacy/Release/$framework/HDF.PInvoke.Tests.dll"
  if (-not (Test-Path $assembly)) {
    throw "The $framework test assembly is missing."
  }

  # Launch Mono explicitly: a CoreCLR test host would not exercise Mono's marshalling behavior.
  $arguments = @("HDF5_NATIVE_PATH=$(ConvertTo-LinuxPath $native)", 'HDF5_EXPECTED_BINDING=legacy', 'mono', (ConvertTo-LinuxPath $runner[0].FullName),
    (ConvertTo-LinuxPath $assembly), "/Logger:trx;LogFileName=$framework.trx", "/ResultsDirectory:$(ConvertTo-LinuxPath $results)")
  if ($Wsl) {
    wsl --exec mono --version
    wsl --cd /tmp --exec env @arguments
  } else {
    mono --version
    Push-Location ([IO.Path]::GetTempPath())
    try {
      env @arguments
    } finally {
      Pop-Location
    }
  }
}
