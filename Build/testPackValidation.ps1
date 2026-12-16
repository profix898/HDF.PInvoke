#requires -Version 7.4

<#
.SYNOPSIS
Regression tests for the archive validator using disposable damaged copies.
.PARAMETER Package
A valid archive used as the baseline.
.PARAMETER RequiredRids
The exact runtime set in the baseline archive.
#>
param(
  [Parameter(Mandatory)][string]$Package,
  [string[]]$RequiredRids = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')
)

$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/validatePack.ps1" -Package $Package -RequiredRids $RequiredRids
$work = Join-Path ([IO.Path]::GetTempPath()) "hdf-package-tests-$([Guid]::NewGuid().ToString('N'))"
$null = New-Item -ItemType Directory $work
try {
  $prefix = "runtimes/$($RequiredRids[0])/native/"
  $manifestPath = "manifests/$($RequiredRids[0])/build-info.json"
  $cases = @(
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
    'missing-szip'
    'unverified-suite'
    'malformed-feature'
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
        'corrupt-targets' { 'build/net461/HDF.PInvoke.targets' }
        'missing-targets' { 'buildTransitive/net461/HDF.PInvoke.targets' }
        'extra-build-asset' { 'build/net8.0/HDF.PInvoke.targets' }
        'corrupt-api-docs' { 'lib/netstandard2.0/HDF.PInvoke.xml' }
        'empty-api-summary' { 'lib/netstandard2.0/HDF.PInvoke.xml' }
        'corrupt-readme' { 'README.md' }
        'wrong-readme-case' { 'README.md' }
        'wrong-frameworks' { 'HDF.PInvoke.nuspec' }
        'wrong-license-metadata' { 'HDF.PInvoke.nuspec' }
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
      if (-not $case.StartsWith('missing-')) {
        $content = 'damaged'
        if ($case -eq 'wrong-readme-case') {
          $target = 'readme.md'
          $content = $original
        }
        if ($case -eq 'empty-api-summary') {
          $content = '<doc><assembly><name>HDF.PInvoke</name></assembly><members><member name="T:HDF.PInvoke.H5"><summary> </summary></member></members></doc>'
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
        if ($case -eq 'missing-szip') {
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
