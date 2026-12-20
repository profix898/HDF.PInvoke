#requires -Version 7.4
<#
.SYNOPSIS
Builds and measures both managed bindings, including isolated loader processes, and checks file interchange.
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
$previous = $env:HDF5_NATIVE_PATH, $env:HDF5_EXPECTED_BINDING, $env:HDF5_TEST_EXCHANGE
$culture = [Globalization.CultureInfo]::InvariantCulture

function Format-Rate($Value) {
  return ([double]::Parse($Value, $culture) * 100).ToString('F1', $culture) + '%'
}

# Sum hit counts, not per-class percentages. Cobertura includes exact branch counts in parentheses.
function Measure-Source($Classes) {
  $lines = $hits = $branches = $taken = 0
  foreach ($class in $Classes) {
    foreach ($line in $class.lines.line) {
      $lines++
      if ([int]$line.hits -gt 0) { $hits++ }
      if ($line.'condition-coverage' -match '\((\d+)/(\d+)\)') {
        $taken += [int]$Matches[1]
        $branches += [int]$Matches[2]
      }
    }
  }
  if (!$lines) { throw 'Empty source coverage group.' }
  return [ordered]@{
    lines = [math]::Round(100 * $hits / $lines, 1)
    branches = if ($branches) { [math]::Round(100 * $taken / $branches, 1) }
  }
}

# One profiler session per binding merges the test host with every loader child process.
$toolVersion = '18.12.0'
$tools = "$PSScriptRoot/Artifacts/coverage-tools/$toolVersion"
$collector = Join-Path $tools $(if ($IsWindows) { 'dotnet-coverage.exe' } else { 'dotnet-coverage' })
if (!(Test-Path -LiteralPath $collector)) {
  dotnet tool install dotnet-coverage --version $toolVersion --tool-path $tools
}

$savedRoot = $env:DOTNET_ROOT
try {
  # A user-local SDK can be on PATH without a system-wide runtime for the tool's apphost.
  if (!$savedRoot) {
    $hostFile = Get-Item -LiteralPath (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source
    $env:DOTNET_ROOT = ($hostFile.ResolveLinkTarget($true) ?? $hostFile).DirectoryName
  }
  $env:HDF5_NATIVE_PATH = (Resolve-Path "$PSScriptRoot/Native/runtimes/$Rid/native").Path
  $env:HDF5_TEST_EXCHANGE = $exchange.FullName
  $summary = @("### Managed coverage ($Rid)", '', '| Binding | Source | Lines | Branches |', '|---|---|---:|---:|')

  foreach ($target in 'modern', 'legacy') {
    $env:HDF5_EXPECTED_BINDING = $target
    $script = if ($target -eq 'legacy') { 'testLegacy.ps1' } else { 'testManaged.ps1' }
    $folder = New-Item -ItemType Directory -Path "$work/$target"
    $report = "$folder/wrapper.cobertura.xml"
    & $collector collect -f cobertura -o $report pwsh -NoProfile -File "$PSScriptRoot/$script" -Rid $Rid

    [xml]$xml = Get-Content $report -Raw
    $modules = $xml.coverage.packages.package
    foreach ($name in 'HDF.PInvoke', 'HDF.PInvoke.LoaderTests', 'HDF.PInvoke.Tests') {
      $module = @($modules | Where-Object name -eq $name)
      if ($module.Count -ne 1 -or [double]$module[0].'line-rate' -le 0) { throw "Missing $name coverage for $target." }
    }

    $classes = ($modules | Where-Object name -eq 'HDF.PInvoke').classes.class
    $groups = [ordered]@{
      all = $classes
      handwritten = @($classes | Where-Object filename -NotMatch '\.g\.cs$')
      generated = @($classes | Where-Object filename -Match '\.g\.cs$')
    }

    foreach ($source in $groups.Keys) {
      $rate = Measure-Source $groups[$source]
      $lines = $rate.lines.ToString('F1', $culture) + '%'
      $branches = if ($null -eq $rate.branches) { '—' } else { $rate.branches.ToString('F1', $culture) + '%' }
      $summary += "| $target | $source | $lines | $branches |"
    }
    $classes | Sort-Object filename, name | ForEach-Object {
      [pscustomobject]@{
        File = $_.filename
        Class = $_.name
        Lines = Format-Rate $_.'line-rate'
        Branches = Format-Rate $_.'branch-rate'
      }
    } | ConvertTo-Html -Title "HDF.PInvoke $target on $Rid" | Set-Content "$folder/index.html"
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
  $env:DOTNET_ROOT = $savedRoot
  $env:HDF5_NATIVE_PATH, $env:HDF5_EXPECTED_BINDING, $env:HDF5_TEST_EXCHANGE = $previous
}
