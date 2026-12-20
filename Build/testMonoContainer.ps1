#requires -Version 7.4
<#
.SYNOPSIS
Runs the existing net462 and net472 suites on a second, pinned Mono runtime in an isolated Linux container.
.PARAMETER TestPlatformDirectory
Directory containing the extracted Microsoft.TestPlatform package used by testMono.ps1.
#>
param([Parameter(Mandatory)][string]$TestPlatformDirectory)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if (!$IsLinux -or (& "$PSScriptRoot/getHostRid.ps1") -ne 'linux-x64') { throw 'Linux x64 is required.' }

$image = 'mono:6.12.0.182@sha256:34d816779b1248b5cfd095770b64ecbaf1798e2aca693a91c11a018dce9c7ad5'
$platform = (Resolve-Path -LiteralPath $TestPlatformDirectory).Path
$runner = @(Get-ChildItem -LiteralPath $platform -Recurse -Filter vstest.console.exe | Where-Object FullName -Match '/net462/')
if ($runner.Count -ne 1) { throw 'Expected one net462 VSTest console.' }

$relative = [IO.Path]::GetRelativePath($platform, $runner[0].FullName)
$native = (Resolve-Path "$PSScriptRoot/Native/runtimes/linux-x64/native").Path
$results = New-Item -ItemType Directory -Force "$PSScriptRoot/Artifacts/tests/linux-x64-mono/6.12"

foreach ($framework in 'net462', 'net472') {
  $tests = (Resolve-Path "$PSScriptRoot/../Tests/HDF.PInvoke.Tests/bin/legacy/Release/$framework").Path

  # The older runtime only needs read access to assemblies and a writable results directory.
  docker run --rm --network none --user "$(id -u):$(id -g)" -e HOME=/tmp -w /tmp `
    -v "${tests}:/tests:ro" -v "${native}:/native:ro" -v "${platform}:/runner:ro" -v "${results}:/results" `
    -e HDF5_NATIVE_PATH=/native -e HDF5_EXPECTED_BINDING=legacy $image `
    mono "/runner/$relative" /tests/HDF.PInvoke.Tests.dll "/Logger:trx;LogFileName=$framework.trx" /ResultsDirectory:/results
}
