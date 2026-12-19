#requires -Version 7.4
<#
.SYNOPSIS
Exercises release policy offline without changing the checkout or creating Git tags.
#>
$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) "hdf-version-$([guid]::NewGuid().ToString('N'))"
$previousRepository = $env:GITHUB_REPOSITORY
try {
  $null = New-Item -ItemType Directory -Path "$root/Build", "$root/Docs"
  Copy-Item "$PSScriptRoot/validateVersion.ps1" "$root/Build/"
  '<Project><PropertyGroup><Hdf5Version>2.3.0</Hdf5Version></PropertyGroup></Project>' | Set-Content "$root/Build/HDF5.props"
  $notes = "$root/Docs/RELEASE_NOTES.md"
  "## 2.3.4`n`nRelease text`n`n## 2.3.3`nEarlier release" | Set-Content $notes

  # Simulate the event, checkout and independently resolved GitHub tag.
  $env:GITHUB_REPOSITORY = 'example/repo'
  $sha = 'a' * 40
  $headSha = $tagSha = $sha
  function git { $headSha }
  function gh {
    if ($args[1] -cne "repos/example/repo/commits/refs/tags/$tag") { throw 'Wrong tag lookup.' }
    $tagSha
  }

  # The package rehearsal also runs the validator against real MSBuild output.
  function dotnet {
    $values = $metadata.Clone()
    if ($args[1] -like '*/HDF.PInvoke.Filters.csproj' -and $override) {
      $values[$override] = 'incorrect'
    }
    @{ Properties = $values } | ConvertTo-Json
  }

  function Assert-Rejected([string]$Tag, [string]$Message, [string]$Commit = $sha) {
    try {
      $null = & "$root/Build/validateVersion.ps1" -Tag $Tag -Commit $Commit -VerifyTag
    } catch {
      if ($_.Exception.Message -like $Message) { return }
      throw
    }
    throw "Accepted an invalid release for $Tag. Expected $Message"
  }

  $override = $null
  foreach ($suffix in '', 'beta.1', 'beta.10', 'rc.2') {
    $version = if ($suffix) { "2.3.4-$suffix" } else { '2.3.4' }
    $tag = "v$version"
    $metadata = @{
      VersionPrefix = '2.3.4'
      VersionSuffix = $suffix
      PackageVersion = $version
      AssemblyVersion = '2.3.0.0'
      FileVersion = '2.3.4.0'
    }
    $release = & "$root/Build/validateVersion.ps1" -Tag $tag -Commit $sha -VerifyTag
    if ($release.Version -cne $version -or $release.Notes -cne 'Release text') { throw "Invalid metadata for $tag." }
  }

  foreach ($invalid in 'v2.3', '2.3.4', 'v02.3.4', 'v2.03.4', 'v2.3.04', 'v2.3.4-beta1',
           'v2.3.4-beta.0', 'v2.3.4-rc.01', 'v2.3.4-RC.1', 'v2.3.4+build', 'v2.3.4-beta.1.2',
           'v2.3.4-preview.1', "v2.3.4`n") {
    Assert-Rejected $invalid 'Expected a canonical*'
  }
  Assert-Rejected $tag 'Expected a full*' 'abc123'
  $headSha = 'b' * 40
  Assert-Rejected $tag 'Checkout * differs*'
  $headSha = $sha
  $tagSha = 'c' * 40
  Assert-Rejected $tag 'Tag * points to*'
  $tagSha = $sha
  Assert-Rejected 'v2.4.0' 'Release * must match*'
  Assert-Rejected 'v2.3.4' '*declares VersionSuffix*'
  foreach ($override in $metadata.Keys) {
    Assert-Rejected $tag "*Filters.csproj declares $override *"
  }
  $override = $null

  foreach ($text in '## 2.3.3', "## 2.3.4`n`n## 2.3.3`nOther", "## 2.3.4`nOne`n## 2.3.4`nTwo", "## 2.3.4`nOne`n## 2.3.4") {
    $text | Set-Content $notes -NoNewline
    Assert-Rejected $tag 'Expected one nonempty*'
  }
  Write-Host 'PASS: release tags, commit identity, package versions, native family and release notes'
} finally {
  $env:GITHUB_REPOSITORY = $previousRepository
  if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
