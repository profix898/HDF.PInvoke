#requires -Version 7.4
<#
.SYNOPSIS
Collects Cobertura coverage on both previously built managed test assemblies.
.DESCRIPTION
Runs each binding in a fresh test host. The last pass reads the legacy file
from the modern binding, completing the bidirectional V110 interchange test.
.PARAMETER Rid
The native runtime staged by buildNative.ps1 or buildManylinux.sh.
.PARAMETER ReferenceReader
Optional independent HDF5 1.10 executable built from Tests/Data/reference.c.
#>
param(
  [Parameter(Mandatory)][ValidateSet('win-x64', 'linux-x64')][string]$Rid,
  [string]$ReferenceReader
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if ($Rid -cne (& "$PSScriptRoot/getHostRid.ps1")) {
  throw 'Coverage must run on the target architecture.'
}

$root = Split-Path $PSScriptRoot -Parent
$project = "$root/Tests/HDF.PInvoke.Tests"
$results = "$PSScriptRoot/Artifacts/coverage/$Rid"
$work = New-Item -ItemType Directory -Path "$results/$([guid]::NewGuid().ToString('N'))"
$exchange = New-Item -ItemType Directory -Path "$work/exchange"
$packages = dotnet msbuild $project -nologo -getProperty:NuGetPackageRoot | Select-Object -Last 1
$previous = $env:HDF5_NATIVE_PATH, $env:HDF5_EXPECTED_BINDING, $env:HDF5_TEST_EXCHANGE

function Format-Rate($Value) {
  $culture = [Globalization.CultureInfo]::InvariantCulture
  return ([double]::Parse($Value, $culture) * 100).ToString('F1', $culture) + '%'
}

try {
  $env:HDF5_NATIVE_PATH = (Resolve-Path "$PSScriptRoot/Native/runtimes/$Rid/native").Path
  $env:HDF5_TEST_EXCHANGE = $exchange.FullName
  $summary = @("### Managed coverage ($Rid)", '', '| Binding | Lines | Branches |', '|---|---:|---:|')
  foreach ($target in 'modern', 'legacy') {
    $env:HDF5_EXPECTED_BINDING = $target
    $legacy = $target -eq 'legacy'
    $folder = if ($legacy) { 'bin/legacy' } else { 'bin' }
    $assembly = "$project/$folder/Release/net10.0/HDF.PInvoke.Tests.dll"

    # Use the exact collector resolved for this test target, including on clean runners.
    $lock = Get-Content "$project/packages.net10.0.$($legacy.ToString().ToLowerInvariant()).lock.json" -Raw | ConvertFrom-Json
    $version = $lock.dependencies.'net10.0'.'Microsoft.CodeCoverage'.resolved
    $adapter = Join-Path $packages "microsoft.codecoverage/$version/build/netstandard2.0"
    dotnet vstest $assembly "--TestAdapterPath:$adapter" '--Collect:Code Coverage;Format=Cobertura' "--ResultsDirectory:$work/$target"

    $files = @(Get-ChildItem "$work/$target" -Recurse -Filter '*.cobertura.xml')
    if ($files.Count -ne 1) { throw "Expected one Cobertura report for $target." }
    [xml]$xml = Get-Content $files[0].FullName -Raw
    $module = @($xml.coverage.packages.package | Where-Object name -eq 'HDF.PInvoke')
    if ($module.Count -ne 1 -or [double]$module[0].'line-rate' -le 0) { throw "Missing wrapper coverage for $target." }
    $summary += "| $target | $(Format-Rate $module[0].'line-rate') | $(Format-Rate $module[0].'branch-rate') |"

    $module[0].classes.class | Sort-Object filename, name | ForEach-Object {
      [pscustomobject]@{
        File = $_.filename
        Class = $_.name
        Lines = Format-Rate $_.'line-rate'
        Branches = Format-Rate $_.'branch-rate'
      }
    } | ConvertTo-Html -Title "HDF.PInvoke $target on $Rid" | Set-Content "$work/$target/index.html"
    if (!(Test-Path "$exchange/$target.h5")) { throw "Missing $target interchange file." }
    if ($ReferenceReader) { & $ReferenceReader read "$exchange/$target.h5" }
  }

  $env:HDF5_EXPECTED_BINDING = 'modern'
  dotnet vstest "$project/bin/Release/net10.0/HDF.PInvoke.Tests.dll" '--Tests:FormatBounds' "--ResultsDirectory:$work/reverse"
  foreach ($target in 'modern', 'legacy') {
    if (!(Test-Path "$exchange/$target.h5.verified")) { throw "$target did not verify its peer's file." }
  }

  $summary | Set-Content "$work/summary.md"
  $summary | Write-Host
  if ($env:GITHUB_STEP_SUMMARY) { $summary | Add-Content $env:GITHUB_STEP_SUMMARY }
} finally {
  $env:HDF5_NATIVE_PATH, $env:HDF5_EXPECTED_BINDING, $env:HDF5_TEST_EXCHANGE = $previous
}
