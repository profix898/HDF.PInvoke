#requires -Version 7.4

<#
.SYNOPSIS
Regression tests for the archive validator using disposable damaged copies.
.PARAMETER Package
The core archive, with the matching Filters archive in the same directory.
.PARAMETER RequiredRids
The exact runtime set in the baseline archive.
#>
param(
  [Parameter(Mandatory)][string]$Package,
  [string[]]$RequiredRids = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')
)

$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/validatePack.ps1" -Package $Package -RequiredRids $RequiredRids
# Change only the selected nuspec value, preserving all other package contents.
function Edit-Manifest([string]$Path, [string]$Id, [string]$Old, [string]$New) {
  $zip = [IO.Compression.ZipFile]::Open($Path, 'Update')
  try {
    $entry = $zip.GetEntry("$Id.nuspec")
    $reader = [IO.StreamReader]::new($entry.Open())
    try { $text = $reader.ReadToEnd() } finally { $reader.Dispose() }
    if (!$text.Contains($Old)) { throw "Missing $Old in $Id.nuspec" }
    $entry.Delete()
    $writer = [IO.StreamWriter]::new($zip.CreateEntry("$Id.nuspec").Open())
    try { $writer.Write($text.Replace($Old, $New)) } finally { $writer.Dispose() }
  } finally {
    $zip.Dispose()
  }
}

function Assert-Rejected([string]$Reason, [scriptblock]$Check) {
  try {
    & $Check
  } catch {
    if ($_.Exception.Message -notlike "$Reason*") { throw }
    Write-Host "PASS: rejected $Reason"
    return
  }
  throw "Expected rejection: $Reason"
}

$work = Join-Path ([IO.Path]::GetTempPath()) "hdf-package-tests-$([Guid]::NewGuid().ToString('N'))"
$null = New-Item -ItemType Directory $work
try {
  $core = Get-Item -LiteralPath $Package
  $version = $core.BaseName.Substring('HDF.PInvoke.'.Length)
  $filters = "HDF.PInvoke.Filters.$version.nupkg"
  $originalFilters = Join-Path $core.DirectoryName $filters
  & "$PSScriptRoot/validatePack.ps1" -Package $originalFilters -Filters -RequiredRids $RequiredRids

  # A stale package should fail even when renamed to the expected candidate filename.
  Copy-Item $Package "$work/HDF.PInvoke.0.0.1.nupkg"
  Copy-Item $originalFilters "$work/$filters"
  $checkApi = { & "$PSScriptRoot/testApiCompatibility.ps1" -PackageDirectory $work -BaselineDirectory $work }
  Assert-Rejected 'Missing API candidate' $checkApi
  $candidate = Join-Path $work $core.Name
  Copy-Item $Package $candidate
  Edit-Manifest $candidate 'HDF.PInvoke' "<version>$version</version>" '<version>0.0.1</version>'
  Assert-Rejected 'Wrong API candidate identity' $checkApi

  Edit-Manifest "$work/$filters" 'HDF.PInvoke.Filters' "[$version]" $version
  Assert-Rejected 'Expected a matching HDF.PInvoke dependency' {
    & "$PSScriptRoot/validatePack.ps1" -Package "$work/$filters" -Filters -RequiredRids $RequiredRids
  }

  $prefix = "runtimes/$($RequiredRids[0])/native/"
  $manifestPath = "manifests/$($RequiredRids[0])/build-info.json"
  $cases = @(
    'wrong-binding'
    'extra-reference'
    'unexpected-dependency'
    'missing-managed'
    'missing-legacy'
    'missing-library'
    'missing-manifest'
    'missing-license'
    'corrupt-license'
    'duplicate-runtime-license'
    'extra-documentation'
    'corrupt-library'
    'extra-rid'
    'extra-runtime-file'
    'extra-manifest'
    'wrong-pin'
    'wrong-libaec-pin'
    'disabled-szip'
    'unverified-suite'
    'malformed-feature'
    'malformed-level'
    'debug-build'
    'misnamed-managed-folder'
    'misnamed-runtime-folder'
    'mixed-runtime-rid'
    'mixed-manifest-rid'
    'duplicate-api-member'
    'unexpected-feature'
    'extra-managed'
    'wrong-readme-case'
    'corrupt-api-docs'
    'empty-api-summary'
    'corrupt-readme'
    'wrong-frameworks'
    'wrong-license-metadata'
    'missing-targets'
    'corrupt-targets'
    'extra-build-asset'
  )

  foreach ($case in $cases) {
    $copy = Join-Path $work "$case.nupkg"
    Copy-Item $Package $copy
    $zip = [IO.Compression.ZipFile]::Open($copy, [IO.Compression.ZipArchiveMode]::Update)
    try {
      $manifestEntry = $zip.GetEntry($manifestPath)
      $reader = [IO.StreamReader]::new($manifestEntry.Open())
      try {
        $manifest = $reader.ReadToEnd() | ConvertFrom-Json
      } finally {
        $reader.Dispose()
      }
      $library = $prefix + $manifest.files[0].name
      $target = switch ($case) {
        'extra-managed' { 'lib/net10.0/HDF.PInvoke.dll' }
        'misnamed-managed-folder' { 'Lib/net8.0/extra.dll' }
        'mixed-runtime-rid' { "runtimes/$($RequiredRids[0].ToUpperInvariant())/native/extra.dll" }
        'mixed-manifest-rid' { "manifests/$($RequiredRids[0].ToUpperInvariant())/extra.json" }
        'misnamed-runtime-folder' { "Runtimes/$($RequiredRids[0])/native/extra.dll" }
        'duplicate-api-member' { 'lib/netstandard2.0/HDF.PInvoke.xml' }
        'corrupt-targets' { 'build/net461/HDF.PInvoke.targets' }
        'missing-targets' { 'buildTransitive/net461/HDF.PInvoke.targets' }
        'extra-build-asset' { 'build/net8.0/HDF.PInvoke.targets' }
        'corrupt-api-docs' { 'lib/netstandard2.0/HDF.PInvoke.xml' }
        'empty-api-summary' { 'lib/netstandard2.0/HDF.PInvoke.xml' }
        'corrupt-readme' { 'README.md' }
        'wrong-readme-case' { 'README.md' }
        'wrong-frameworks' { 'HDF.PInvoke.nuspec' }
        'wrong-license-metadata' { 'HDF.PInvoke.nuspec' }
        'wrong-binding' { 'lib/net8.0/HDF.PInvoke.dll' }
        'extra-reference' { 'ref/net8.0/HDF.PInvoke.dll' }
        'unexpected-dependency' { 'HDF.PInvoke.nuspec' }
        'missing-managed' { 'lib/net8.0/HDF.PInvoke.dll' }
        'missing-legacy' { 'lib/netstandard2.0/HDF.PInvoke.dll' }
        'missing-library' { $library }
        'missing-manifest' { $manifestPath }
        'missing-license' { 'LICENSE.txt' }
        'corrupt-license' { 'LICENSE.txt' }
        'duplicate-runtime-license' { "${prefix}Licenses/zlib.txt" }
        'extra-documentation' { 'ADVANCED.md' }
        'corrupt-library' { $library }
        'extra-rid' { 'runtimes/unexpected/native/fake.so' }
        'extra-runtime-file' { "${prefix}unverified.so" }
        'extra-manifest' { "manifests/$($RequiredRids[0])/extra.json" }
        default { $manifestPath }
      }

      $entry = $zip.GetEntry($target)
      $original = ''
      if ($target -eq 'HDF.PInvoke.nuspec' -or $case -eq 'wrong-readme-case') {
        $reader = [IO.StreamReader]::new($entry.Open())
        try {
          $original = $reader.ReadToEnd()
        } finally {
          $reader.Dispose()
        }
      }
      if ($entry) {
        $entry.Delete()
      }
      if ($case -eq 'wrong-binding') {
        $inputStream = $zip.GetEntry('lib/netstandard2.0/HDF.PInvoke.dll').Open()
        $outputStream = $zip.CreateEntry($target).Open()
        try {
          $inputStream.CopyTo($outputStream)
        } finally {
          $inputStream.Dispose()
          $outputStream.Dispose()
        }
      } elseif (-not $case.StartsWith('missing-')) {
        $content = 'damaged'
        if ($case -eq 'wrong-readme-case') {
          $target = 'readme.md'
          $content = $original
        }
        if ($case -eq 'malformed-level') {
          $manifest.upstreamTests.expressLevel = '1'
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'debug-build') {
          $manifest.configuration = 'Debug'
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'duplicate-api-member') {
          $member = '<member name="T:HDF.PInvoke.H5"><summary>HDF5 library.</summary></member>'
          $content = "<doc><assembly><name>HDF.PInvoke</name></assembly><members>$member$member</members></doc>"
        }
        if ($case -eq 'empty-api-summary') {
          $content = '<doc><assembly><name>HDF.PInvoke</name></assembly><members><member name="T:HDF.PInvoke.H5"><summary> </summary></member></members></doc>'
        }
        if ($case -eq 'unexpected-dependency') {
          $content = $original.Replace('<group targetFramework="net8.0" />', '<group targetFramework="net8.0"><dependency id="Extra" version="1.0.0" /></group>')
        }
        if ($case -eq 'wrong-frameworks') {
          $content = $original.Replace('targetFramework="net8.0"', 'targetFramework="net10.0"')
        }
        if ($case -eq 'wrong-license-metadata') {
          $content = $original.Replace('>LICENSE.txt<', '>other.txt<')
        }
        if ($case -eq 'wrong-libaec-pin') {
          $manifest.libaecRevision = 'wrong'
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'disabled-szip') {
          $manifest.features.szip = $false
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'wrong-pin') {
          $manifest.hdf5Revision = 'wrong'
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'malformed-feature') {
          $manifest.features.deflate = 'true'
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'unexpected-feature') {
          $manifest.features.threadSafe = $true
          $content = $manifest | ConvertTo-Json -Depth 10
        }
        if ($case -eq 'unverified-suite') {
          $manifest.upstreamTests.passed = $false
          $content = $manifest | ConvertTo-Json -Depth 10
        }

        $writer = [IO.StreamWriter]::new($zip.CreateEntry($target).Open())
        try {
          $writer.Write($content)
        } finally {
          $writer.Dispose()
        }
      }
    } finally {
      $zip.Dispose()
    }
    $rejected = $false
    try {
      & "$PSScriptRoot/validatePack.ps1" -Package $copy -RequiredRids $RequiredRids
    } catch {
      # Check the reason when a damaged manifest could otherwise mask a regression.
      if ($case -eq 'wrong-binding' -and $_.Exception.Message -notlike 'Wrong target framework*') { throw }
      if ($case -eq 'unexpected-dependency' -and $_.Exception.Message -notlike 'Unexpected package dependency*') { throw }
      if ($case -eq 'disabled-szip' -and $_.Exception.Message -notlike 'Unexpected native feature szip*') { throw }
      if ($case -eq 'mixed-runtime-rid' -and $_.Exception.Message -notlike 'Package runtime set differs*') { throw }
      if ($case -eq 'mixed-manifest-rid' -and $_.Exception.Message -notlike 'Package manifest set differs*') { throw }
      $rejected = $true
    }
    if (-not $rejected) {
      throw "Validator accepted $case"
    }
    Write-Information "PASS: rejected $case" -InformationAction Continue
  }
} finally {

  # This directory is created above, never taken from user input.
  $resolved = (Resolve-Path -LiteralPath $work).Path
  $expected = [IO.Path]::GetFullPath($work)
  if ($resolved -ne $expected -or -not $resolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove an unexpected test directory.'
  }
  Remove-Item -LiteralPath $resolved -Recurse -Force
}
