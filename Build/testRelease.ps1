#requires -Version 7.4
<#
.SYNOPSIS
Rehearses release preparation and verifies that invalid provenance and mismatched symbols fail.
#>
param(
  [Parameter(Mandatory)][string]$Package,
  [string[]]$RequiredRids
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Join-Path ([IO.Path]::GetTempPath()) "hdf-release-$([guid]::NewGuid().ToString('N'))"
$null = New-Item -ItemType Directory $root
try {
  $packageFile = Get-Item $Package
  $name = $packageFile.BaseName
  $version = $name.Substring('HDF.PInvoke.'.Length)
  $options = @{
    Package = $packageFile.FullName
    Tag = "v$version"
    Commit = (git -C $PSScriptRoot rev-parse HEAD)
    Repository = if ($env:GITHUB_REPOSITORY) { $env:GITHUB_REPOSITORY } else { 'profix898/HDF.PInvoke' }
    OutputDirectory = "$root/assets"
  }
  if ($RequiredRids) { $options.RequiredRids = $RequiredRids }
  & "$PSScriptRoot/prepareRelease.ps1" @options
  $notes = Get-Content "$root/assets/notes.md" -Raw
  if ([string]::IsNullOrWhiteSpace($notes)) { throw 'Empty release notes.' }

  # A release section may have no links. Any local guide links must use the exact package tag.
  $docs = "https://github.com/$($options.Repository)/blob/v$version/Docs/"
  foreach ($link in [regex]::Matches($notes, '\]\((?<target>(?:https://github\.com/[^)]+/blob/[^)]+/Docs/)?[A-Za-z_]+\.md)\)')) {
    if (!$link.Groups['target'].Value.StartsWith($docs, [StringComparison]::Ordinal)) {
      throw "Expected a documentation link pinned to $($options.Tag)."
    }
  }
  $checksums = Get-Content "$root/assets/SHA256SUMS"
  if ($checksums.Count -ne 6) { throw 'Expected six release assets.' }
  foreach ($line in $checksums) {
    $expected, $file = $line.Split('  ', [StringSplitOptions]::None)
    if ((Get-FileHash "$root/assets/$file").Hash -ne $expected) { throw "Checksum mismatch for $file" }
  }
  $sbom = Get-Content "$root/assets/$name.spdx.json" -Raw | ConvertFrom-Json
  $wrapper = $sbom.packages[0]
  $sources = Get-Content "$PSScriptRoot/../AddOns/HDF.PInvoke.Filters/Native/sources.json" -Raw | ConvertFrom-Json
  foreach ($source in $sources) {
    $id = 'SPDXRef-' + $source.id.Replace('_', '-')
    $component = $sbom.packages | Where-Object SPDXID -ceq $id
    if ($component.versionInfo -cne $source.version -or $component.downloadLocation -cne $source.url -or
        $component.licenseConcluded -cne $source.license -or $component.checksums[0].checksumValue -cne $source.sha256 -or
        $id -cnotin $sbom.relationships.relatedSpdxElement) {
      throw "Invalid source inventory for $id."
    }
  }
  if ($sbom.hasExtractedLicensingInfos[0].extractedText -notmatch 'The HDF Group' -or
      $sbom.hasExtractedLicensingInfos[1].extractedText -notmatch 'Enhancements' -or
      $sbom.packages[1].licenseConcluded -notmatch 'LicenseRef-HDFPlugins' -or
      'NOASSERTION' -in $sbom.packages.licenseConcluded -or
      $sbom.packages.Count -ne 8 -or 'SPDXRef-lzf' -cnotin $sbom.packages.SPDXID -or
      'Zstandard' -notin $sbom.packages.name -or
      $sbom.packages[1].checksums[0].checksumValue -ne (Get-FileHash "$root/assets/HDF.PInvoke.Filters.$version.nupkg").Hash -or
      'libaec' -notin $sbom.packages.name -or
      'SPDXRef-Libaec' -notin $sbom.relationships.relatedSpdxElement -or $wrapper.versionInfo -cne $version -or
      $wrapper.downloadLocation -cne "https://github.com/$($options.Repository)/releases/download/v$version/$name.nupkg" -or
      $wrapper.checksums[0].checksumValue -ne (Get-FileHash $Package).Hash) {
    throw 'Unexpected release inventory.'
  }

  # The review must identify the exact artifact and all payloads before approval.
  $review = @{
    Directory = 'assets'
    Repository = $options.Repository
    Tag = $options.Tag
    Commit = $options.Commit
    RunUrl = 'https://github.com/example/repo/actions/runs/123'
    ArtifactUrl = 'https://github.com/example/repo/actions/runs/123/artifacts/456'
  }
  Push-Location $root
  try {
    $summary = & "$PSScriptRoot/writeReleaseSummary.ps1" @review
  } finally {
    Pop-Location
  }
  $kind = if ($version.Contains('-')) { 'pre-release' } else { 'stable release' }
  foreach ($value in @($review.Commit, $review.Tag, $review.ArtifactUrl, "GitHub $kind", 'NuGet.org** — Disabled', $name)) {
    if (!$summary.Contains($value)) { throw "Missing review detail: $value" }
  }
  foreach ($line in $checksums) {
    $expected, $file = $line.Split('  ', [StringSplitOptions]::None)
    if (!$summary.Contains($expected) -or !$summary.Contains($file)) { throw "Incomplete review for $file" }
  }

  $review.Directory = $options.OutputDirectory
  $checksumPath = "$root/assets/SHA256SUMS"
  $original = [IO.File]::ReadAllBytes($checksumPath)
  try {
    foreach ($case in 'missing', 'duplicate', 'unexpected') {
      $damaged = $checksums.Clone()
      switch ($case) {
        'missing' { $damaged = $damaged[1..5] }
        'duplicate' { $damaged[0] = $damaged[1] }
        'unexpected' { $damaged[0] = ('0' * 64) + '  unexpected.txt' }
      }
      $damaged | Set-Content -LiteralPath $checksumPath
      try {
        $null = & "$PSScriptRoot/writeReleaseSummary.ps1" @review
        throw "Summary accepted $case checksum."
      } catch {
        if ($_.Exception.Message -notmatch '^(Incomplete|Invalid or duplicate) release checksum') { throw }
      }
    }
  } finally {
    [IO.File]::WriteAllBytes($checksumPath, $original)
  }

  foreach ($case in @(
    @{ Repository = 'example/fork'; Tag = 'v1.0.0' }
    @{ Repository = 'HDFGroup/HDF.PInvoke'; Tag = 'v1.0.0-beta.1' }
    @{ Repository = 'HDFGroup/HDF.PInvoke'; Tag = 'v1.0.0-rc.1' }
  )) {
    $review.Repository = $case.Repository
    $review.Tag = $case.Tag
    try {
      & "$PSScriptRoot/writeReleaseSummary.ps1" @review -PublishNuGet
      throw 'Unexpected NuGet destination.'
    } catch {
      if ($_.Exception.Message -notlike 'Only stable upstream*') { throw }
    }
  }

  # Publishing a retry must never replace a different set of release assets.
  $retry = $options.Clone()
  $retry.OutputDirectory = "$root/retry"
  & "$PSScriptRoot/prepareRelease.ps1" @retry
  if ((Get-FileHash "$root/assets/SHA256SUMS").Hash -ne (Get-FileHash "$root/retry/SHA256SUMS").Hash) {
    throw 'Release assets changed between rehearsals.'
  }

  function Assert-Rejected($Overrides, $ExpectedError) {
    $arguments = $options.Clone()
    $arguments.OutputDirectory = "$root/rejected"
    foreach ($key in $Overrides.Keys) { $arguments[$key] = $Overrides[$key] }
    try {
      & "$PSScriptRoot/prepareRelease.ps1" @arguments
    } catch {
      if ($_.Exception.Message -like $ExpectedError) { return }
      throw
    }
    throw "Invalid release passed validation: $ExpectedError"
  }
  # Release preparation must enforce the same policy as the early CI check.
  Assert-Rejected @{ Tag = 'v1.2.3-beta.0' } 'Expected a canonical*'
  $other = if ($version.Contains('-')) { $version.Split('-')[0] } else { "$version-rc.1" }
  Assert-Rejected @{ Tag = "v$other" } '*declares VersionSuffix*'
  Assert-Rejected @{ Commit = ('0' * 40) } 'Release package identity*'
  Assert-Rejected @{ Repository = 'example/other' } 'Release package identity*'

  # A damaged plugin must fail even when the core package and both symbol packages are intact.
  $filters = "HDF.PInvoke.Filters.$version.nupkg"
  $zip = [IO.Compression.ZipFile]::Open("$root/assets/$filters", 'Update')
  try {
    $entry = $zip.Entries | Where-Object FullName -like 'runtimes/*/native/*' | Select-Object -First 1
    $stream = $entry.Open()
    try {
      $first = $stream.ReadByte()
      $stream.Position = 0
      $stream.WriteByte($first -bxor 1)
    } finally { $stream.Dispose() }
  } finally { $zip.Dispose() }
  Assert-Rejected @{ Package = "$root/assets/$name.nupkg" } 'Filter hash mismatch*'
  Copy-Item (Join-Path $packageFile.DirectoryName $filters) "$root/assets/$filters" -Force

  # A build directory may contain other plugins from a previous configuration.
  $zip = [IO.Compression.ZipFile]::Open("$root/assets/$filters", 'Update')
  try {
    $entry = $zip.Entries | Where-Object FullName -like 'runtimes/*/native/*H5Zlzf.*' | Select-Object -First 1
    $stream = $zip.CreateEntry($entry.FullName.Replace('H5Zlzf', 'H5Zextra')).Open()
    try { $stream.WriteByte(1) } finally { $stream.Dispose() }
  } finally { $zip.Dispose() }
  Assert-Rejected @{ Package = "$root/assets/$name.nupkg" } 'Unexpected filter asset*'
  Copy-Item (Join-Path $packageFile.DirectoryName $filters) "$root/assets/$filters" -Force

  # Omitting even one codec or its redistribution terms invalidates the package.
  foreach ($pattern in 'runtimes/*/native/*H5Zlzf.*', 'LICENSE.txt') {
    $zip = [IO.Compression.ZipFile]::Open("$root/assets/$filters", 'Update')
    try {
      $entry = $zip.Entries | Where-Object FullName -like $pattern | Select-Object -First 1
      $entry.Delete()
    } finally { $zip.Dispose() }
    Assert-Rejected @{ Package = "$root/assets/$name.nupkg" } 'Missing or empty package entry*'
    Copy-Item (Join-Path $packageFile.DirectoryName $filters) "$root/assets/$filters" -Force
  }

  # Rehearse a retry offline. Only the repository signature may differ from the approved payload.
  & {
    $approved = "$root/HDF.PInvoke.1.0.0.nupkg"
    $indexed = "$root/indexed.nupkg"
    Copy-Item $packageFile.FullName $approved
    function Invoke-WebRequest($Uri, $OutFile, [switch]$PassThru, [switch]$SkipHttpErrorCheck, $OperationTimeoutSeconds) {
      if ($Uri -cne 'https://api.nuget.org/v3-flatcontainer/hdf.pinvoke/1.0.0/hdf.pinvoke.1.0.0.nupkg') { throw $Uri }
      if (!(Test-Path $indexed)) { return @{ StatusCode = 404 } }
      Copy-Item $indexed $OutFile
      return @{ StatusCode = 200 }
    }
    function dotnet {
      if ($args[0] -ne 'nuget' -or $args[1] -ne 'verify' -or $args[2] -ne '--all') { throw 'Unexpected command.' }
    }

    & "$PSScriptRoot/verifyPublished.ps1" -Package $approved -BeforePush
    Copy-Item $approved $indexed
    $zip = [IO.Compression.ZipFile]::Open($indexed, 'Update')
    try { $null = $zip.CreateEntry('.signature.p7s') } finally { $zip.Dispose() }
    & "$PSScriptRoot/verifyPublished.ps1" -Package $approved

    $zip = [IO.Compression.ZipFile]::Open($indexed, 'Update')
    try {
      $zip.GetEntry('README.md').Delete()
      $null = $zip.CreateEntry('README.md')
    } finally { $zip.Dispose() }
    try {
      & "$PSScriptRoot/verifyPublished.ps1" -Package $approved -BeforePush
      throw 'Accepted different published content.'
    } catch {
      if ($_.Exception.Message -notlike 'Published content differs*README.md*') { throw }
    }
  }

  # Replace one PDB with the other target's valid but unrelated portable PDB.
  $zip = [IO.Compression.ZipFile]::Open("$root/assets/$name.snupkg", 'Update')
  try {
    $zip.GetEntry('lib/net8.0/HDF.PInvoke.pdb').Delete()
    $source = $zip.GetEntry('lib/netstandard2.0/HDF.PInvoke.pdb').Open()
    $target = $zip.CreateEntry('lib/net8.0/HDF.PInvoke.pdb').Open()
    try { $source.CopyTo($target) } finally { $source.Dispose(); $target.Dispose() }
  } finally { $zip.Dispose() }
  Assert-Rejected @{ Package = "$root/assets/$name.nupkg" } 'Mismatched portable PDB*'
  Write-Host 'PASS: release files, tag, repository, commit and matching portable symbols'
} finally {
  $resolved = (Resolve-Path -LiteralPath $root).Path
  if ([IO.Path]::GetDirectoryName($resolved) -eq [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\','/') -and
    [IO.Path]::GetFileName($resolved) -match '^hdf-release-[0-9a-f]{32}$') {
    Remove-Item -LiteralPath $resolved -Recurse -Force
  }
}
