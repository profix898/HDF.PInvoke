#requires -Version 7.4
<#
.SYNOPSIS
Formats the verified release inventory for a maintainer reviewing a tagged build.
.DESCRIPTION
Run after prepareRelease.ps1. The caller supplies links to the current CI run
and the immutable artifact that the release job will download after approval.
#>
param(
  [Parameter(Mandatory)][string]$Directory,
  [Parameter(Mandatory)][string]$Tag,
  [Parameter(Mandatory)][string]$Commit,
  [Parameter(Mandatory)][string]$Repository,
  [Parameter(Mandatory)][uri]$RunUrl,
  [Parameter(Mandatory)][uri]$ArtifactUrl,
  [switch]$CiPassed,
  [switch]$PublishNuGet
)

$ErrorActionPreference = 'Stop'
$version = $Tag.Substring(1)
$kind = if ($Tag.Contains('-')) { 'pre-release' } else { 'stable release' }
if ($PublishNuGet -and ($Tag.Contains('-') -or $Repository -ne 'HDFGroup/HDF.PInvoke')) {
  throw 'Only stable upstream releases are eligible for NuGet publishing.'
}

# Resolve relative paths before passing them to .NET, which uses the process directory.
$Directory = (Resolve-Path -LiteralPath $Directory).ProviderPath
$inventory = Get-Content "$Directory/HDF.PInvoke.$version.spdx.json" -Raw | ConvertFrom-Json
$native = $inventory.packages | Where-Object SPDXID -ceq 'SPDXRef-HDF5'
$archive = [IO.Compression.ZipFile]::OpenRead("$Directory/native-build-manifests.zip")
try {
  $rids = @($archive.Entries | Where-Object Name -ceq 'build-info.json' |
    ForEach-Object { $_.FullName.Split('/')[1] } | Sort-Object -Unique)
} finally {
  $archive.Dispose()
}
if (!$native.versionInfo -or !$rids.Count) { throw 'Incomplete release inventory.' }

$repo = "https://github.com/$Repository"
$destination = if ($PublishNuGet) { 'Publish both packages and symbols' } else { 'Disabled' }
# Only review a complete inventory. Reject duplicates and unknown paths before reading any asset.
$expected = @(
  "HDF.PInvoke.$version.nupkg"
  "HDF.PInvoke.$version.snupkg"
  "HDF.PInvoke.Filters.$version.nupkg"
  "HDF.PInvoke.Filters.$version.snupkg"
  "HDF.PInvoke.$version.spdx.json"
  'native-build-manifests.zip'
)
$checksums = @(Get-Content -LiteralPath "$Directory/SHA256SUMS")
if ($checksums.Count -ne $expected.Count) { throw 'Incomplete release checksum inventory.' }

$lines = @(
  "## Review $Tag for GitHub $kind"
  ''
  "**[$Repository]($repo)** · [$Commit]($repo/commit/$Commit) · [Release notes]($repo/blob/$Commit/Docs/RELEASE_NOTES.md)"
  ''
  "Approval publishes the GitHub $kind with the files below. **NuGet.org** — $destination."
  ''
  "[Download release-assets]($ArtifactUrl) · [CI jobs and test logs]($RunUrl) · [Managed coverage and artifacts]($RunUrl#artifacts)"
  ''
  "Both packages target **net8.0** and **netstandard2.0** with native HDF5 **$($native.versionInfo)**."
  ''
  if ($CiPassed) {
    "Native, managed and package consumer checks passed for $($rids.Count) runtimes, including NativeAOT. Mono passed on linux-x64."
  } else {
    "The package contains $($rids.Count) runtimes. This local rehearsal verifies the release files only."
  }
  ''
  ($rids -join ', ')
  ''
  '| Asset | Bytes | SHA-256 |'
  '|---|---:|---|'
  foreach ($line in $checksums) {
    if ($line -cnotmatch '^([a-f0-9]{64})  (.+)$' -or $Matches[2] -cnotin $expected) {
      throw 'Invalid or duplicate release checksum entry.'
    }
    $hash, $name = $Matches[1], $Matches[2]
    $expected = @($expected | Where-Object { $_ -cne $name })
    $asset = Get-Item -LiteralPath (Join-Path $Directory $name)
    if ((Get-FileHash $asset.FullName).Hash -ne $hash) { throw "Checksum mismatch for $name" }
    '| {0} | {1} | `{2}` |' -f $name, $asset.Length, $hash
  }
  ''
  'Check SHA256SUMS and notes.md in the download before approving the release environment.'
)
$lines -join "`n"
