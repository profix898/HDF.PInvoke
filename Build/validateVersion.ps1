#requires -Version 7.4
<#
.SYNOPSIS
Checks a release tag against both package projects, native pins and release notes.
.PARAMETER VerifyTag
Check the live GitHub tag and local checkout against the event commit. Omit for
offline rehearsals before a tag exists. Requires gh with repository read access.
.OUTPUTS
The version and release metadata used to prepare the verified package pair.
#>
param(
  [Parameter(Mandatory)][string]$Tag,
  [Parameter(Mandatory)][string]$Commit,
  [switch]$VerifyTag
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent

# Reject noncanonical forms before using the tag in a URL or a file name.
$number = '(?:0|[1-9][0-9]*)'
$match = [regex]::Match($Tag, "^v(?<core>$number\.$number\.$number)(?:-(?<suffix>(?:beta|rc)\.[1-9][0-9]*))?\z")
if (!$match.Success) {
  throw 'Expected a canonical release tag vX.Y.Z, vX.Y.Z-beta.N or vX.Y.Z-rc.N with N starting at 1.'
}
if ($Commit -cnotmatch '^[a-f0-9]{40}\z') { throw 'Expected a full lowercase commit SHA.' }

if ($VerifyTag) {
  if (!$env:GITHUB_REPOSITORY) { throw 'GITHUB_REPOSITORY is required to verify the tag.' }
  $head = git -C $root rev-parse HEAD
  if ($head -cne $Commit) { throw "Checkout $head differs from the event commit $Commit." }

  # Resolve both annotated and lightweight tags to the underlying commit.
  $target = gh api "repos/$env:GITHUB_REPOSITORY/commits/refs/tags/$Tag" --jq .sha
  if ($target -cne $Commit) { throw "Tag $Tag points to $target instead of $Commit." }
}

$core = $match.Groups['core'].Value
$version = $Tag.Substring(1)
$family = ([version]$core).ToString(2)
[xml]$pins = Get-Content "$PSScriptRoot/HDF5.props" -Raw
$native = $pins.Project.PropertyGroup
if ($family -ne ([version]$native.Hdf5Version).ToString(2)) {
  throw "Release $Tag must match the major and minor versions of HDF5 $($native.Hdf5Version)."
}

# Evaluate imports and project overrides without restoring packages or running build targets.
$expected = [ordered]@{
  VersionPrefix = $core
  VersionSuffix = $match.Groups['suffix'].Value
  PackageVersion = $version
  AssemblyVersion = "$family.0.0"
  FileVersion = "$core.0"
}
$properties = $expected.Keys -join ','
foreach ($project in 'Sources/HDF.PInvoke/HDF.PInvoke.csproj', 'AddOns/HDF.PInvoke.Filters/HDF.PInvoke.Filters.csproj') {
  $json = dotnet msbuild "$root/$project" -nologo "-getProperty:$properties"
  $actual = ($json -join "`n" | ConvertFrom-Json).Properties
  foreach ($key in $expected.Keys) {
    if ($actual.$key -cne $expected[$key]) {
      throw "$project declares $key '$($actual.$key)'. Expected '$($expected[$key])' for $Tag."
    }
  }
}

$notes = Get-Content "$root/Docs/RELEASE_NOTES.md" -Raw
$sections = [regex]::Matches($notes, "(?ms)^## $([regex]::Escape($core))(?:\r?\n|\z)(.*?)(?=^## |\z)")
if ($sections.Count -ne 1 -or !$sections[0].Groups[1].Value.Trim()) {
  throw "Expected one nonempty '## $core' section in Docs/RELEASE_NOTES.md."
}

[pscustomobject]@{
  Version = $version
  AssemblyVersion = $expected.AssemblyVersion
  FileVersion = $expected.FileVersion
  Native = $native
  Notes = $sections[0].Groups[1].Value.Trim()
}
