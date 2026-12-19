#requires -Version 7.4
<#
.SYNOPSIS
Checks the exact package pair and creates release assets without publishing.
.PARAMETER RequiredRids
Override only for a local rehearsal with a partial package.
#>
param(
  [Parameter(Mandatory)][string]$Package,
  [Parameter(Mandatory)][string]$Tag,
  [Parameter(Mandatory)][string]$Commit,
  [Parameter(Mandatory)][string]$Repository,
  [Parameter(Mandatory)][string]$OutputDirectory,
  [string[]]$RequiredRids
)

$ErrorActionPreference = 'Stop'
# Only the package and informational versions carry the optional release suffix.
$number = '(?:0|[1-9][0-9]*)'
$match = [regex]::Match($Tag, "^v(?<core>$number\.$number\.$number)(?:-(?:beta|rc)\.[1-9][0-9]*)?\z")
if (!$match.Success -or $Commit -cnotmatch '^[a-f0-9]{40}\z') {
  throw 'Expected a canonical release tag and a full commit SHA.'
}
$core = $match.Groups['core'].Value
$version = $Tag.Substring(1)
$prefix = "HDF.PInvoke.$version"
$packageFile = Get-Item -LiteralPath $Package
if ($packageFile.Name -cne "$prefix.nupkg") { throw 'Tag and package filename differ.' }
$symbolFile = Get-Item -LiteralPath (Join-Path $packageFile.DirectoryName "$prefix.snupkg")
$validation = @{ Package = $packageFile.FullName }
if ($RequiredRids) { $validation.RequiredRids = $RequiredRids }
& "$PSScriptRoot/validatePack.ps1" @validation

[xml]$pins = Get-Content "$PSScriptRoot/HDF5.props" -Raw
$native = $pins.Project.PropertyGroup
$family = ([version]$core).ToString(2)
if ($family -ne ([version]$native.Hdf5Version).ToString(2)) { throw 'Native and managed release families differ.' }
$repoUrl = "https://github.com/$Repository"
$notes = Get-Content "$PSScriptRoot/../Docs/RELEASE_NOTES.md" -Raw
$section = [regex]::Match($notes, "(?ms)^## $([regex]::Escape($core))\r?\n(.*?)(?=^## |\z)")
if (!$section.Success -or !$section.Groups[1].Value.Trim()) { throw "Missing release notes for $core" }

# Read only known paths from the archives, never extract arbitrary entry names.
function Read-Asset($Archive, [string]$Name) {
  $entries = @($Archive.Entries | Where-Object FullName -eq $Name)
  if ($entries.Count -ne 1 -or $entries[0].FullName -cne $Name) { throw "Expected one $Name" }
  $stream = $entries[0].Open()
  $buffer = [IO.MemoryStream]::new()
  try {
    $stream.CopyTo($buffer)
    return ,$buffer.ToArray()
  } finally {
    $stream.Dispose()
    $buffer.Dispose()
  }
}

$filterPrefix = "HDF.PInvoke.Filters.$version"
$filterFile = Get-Item -LiteralPath (Join-Path $packageFile.DirectoryName "$filterPrefix.nupkg")
$filterSymbols = Get-Item -LiteralPath (Join-Path $packageFile.DirectoryName "$filterPrefix.snupkg")
$validation.Package = $filterFile.FullName
& "$PSScriptRoot/validatePack.ps1" @validation -Filters

function Test-ReleasePair($packageId, $packageFile, $symbolFile) {
  $archive = [IO.Compression.ZipFile]::OpenRead($packageFile.FullName)
  $symbols = [IO.Compression.ZipFile]::OpenRead($symbolFile.FullName)
  try {
    # Use the package timestamp so retries with the same input reproduce the inventory.
    $created = $archive.GetEntry("$packageId.nuspec").LastWriteTime.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ')
    foreach ($zip in @($archive, $symbols)) {
      [xml]$spec = [Text.Encoding]::UTF8.GetString((Read-Asset $zip "$packageId.nuspec")).TrimStart([char]0xfeff)
      $metadata = $spec.package.metadata
      if ($metadata.id -cne $packageId -or $metadata.version -cne $version -or
        $metadata.repository.commit -cne $Commit -or $metadata.repository.url -ne $repoUrl) {
        throw 'Release package identity, version, repository or commit differs from the tag build.'
      }
    }

    # Pair each portable PDB with the CodeView identifier embedded in its assembly.
    foreach ($tfm in 'net8.0', 'netstandard2.0') {
      $dll = Read-Asset $archive "lib/$tfm/$packageId.dll"
      $pdb = Read-Asset $symbols "lib/$tfm/$packageId.pdb"
      $pe = [Reflection.PortableExecutable.PEReader]::new([IO.MemoryStream]::new($dll))
      $provider = [Reflection.Metadata.MetadataReaderProvider]::FromPortablePdbStream([IO.MemoryStream]::new($pdb))
      try {
        $reader = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $assembly = $reader.GetAssemblyDefinition()
        if ($assembly.Version.ToString() -ne "$family.0.0") { throw "Wrong assembly version for $tfm" }
        $codeView = @($pe.ReadDebugDirectory() | Where-Object Type -eq CodeView)
        $pdbId = [Reflection.Metadata.BlobContentId]::new($provider.GetMetadataReader().DebugMetadataHeader.Id)
        if ($codeView.Count -ne 1 -or $pe.ReadCodeViewDebugDirectoryData($codeView[0]).Guid -ne $pdbId.Guid -or $codeView[0].Stamp -ne $pdbId.Stamp) {
          throw "Mismatched portable PDB for $tfm"
        }
        $temp = New-TemporaryFile
        try {
          [IO.File]::WriteAllBytes($temp.FullName, $dll)
          $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($temp.FullName)
          if ($info.ProductVersion -cne "$version+$Commit") {
            throw "Wrong informational version for $tfm ($($info.ProductVersion))"
          }
          if ($info.FileVersion -ne "$core.0") {
            throw "Wrong file version for $tfm"
          }
        } finally { Remove-Item -LiteralPath $temp.FullName }
      } finally {
        $provider.Dispose()
        $pe.Dispose()
      }
    }
    return $created
  } finally {
    $archive.Dispose()
    $symbols.Dispose()
  }
}

$created = Test-ReleasePair 'HDF.PInvoke' $packageFile $symbolFile
$null = Test-ReleasePair 'HDF.PInvoke.Filters' $filterFile $filterSymbols
$out = New-Item -ItemType Directory -Path $OutputDirectory -ErrorAction Stop
$manifests = [IO.Compression.ZipFile]::Open("$out/native-build-manifests.zip", 'Create')
try {
  foreach ($file in $packageFile, $symbolFile, $filterFile, $filterSymbols) {
    Copy-Item -LiteralPath $file.FullName -Destination $out.FullName
    if ($file.Extension -ne '.nupkg') { continue }
    $archive = [IO.Compression.ZipFile]::OpenRead($file.FullName)
    try {
      foreach ($entry in $archive.Entries | Where-Object FullName -like 'manifests/*/*') {
        $dest = $manifests.CreateEntry($entry.FullName)
        $dest.LastWriteTime = $entry.LastWriteTime
        $stream = $dest.Open()
        try { $stream.Write((Read-Asset $archive $entry.FullName)) } finally { $stream.Dispose() }
      }
    } finally { $archive.Dispose() }
  }
} finally { $manifests.Dispose() }

# SPDX describes the distributed components. Per-RID binary hashes are in the manifests.
function New-Component($Name, $Version, $Source, $Id, $License) {
  return [ordered]@{
    SPDXID = "SPDXRef-$Id"; name = $Name; versionInfo = $Version; downloadLocation = $Source
    filesAnalyzed = $false; licenseConcluded = $License; licenseDeclared = 'NOASSERTION'; copyrightText = 'NOASSERTION'
  }
}
$filters = "$PSScriptRoot/../AddOns/HDF.PInvoke.Filters"
$sources = Get-Content "$filters/Native/sources.json" -Raw | ConvertFrom-Json
$license = (Get-Content "$filters/LICENSE.txt" -Raw).Replace("`r", '')
$terms = [regex]::Match($license, '(?s)--- hdf_plugins/COPYING ---\n\n(.+?)\n\n--- ').Groups[1].Value
if (!$terms) { throw 'Missing HDF Group plugin license.' }

# Preserve the full enhancement terms and redistribution notices in the inventory.
$coreLicense = (Get-Content "$PSScriptRoot/../LICENSE.txt" -Raw).Replace("`r", '')
$coreTerms = [regex]::Match($coreLicense, '(?s)^(.*?)\n\nBundled zlib\n').Groups[1].Value
if (!$coreTerms) { throw 'Missing HDF5 license.' }
$filterTerms = ($sources.license -split ' AND ' | Sort-Object -Unique) -join ' AND '

$components = @(
  New-Component 'HDF.PInvoke' $version "$repoUrl/releases/download/$Tag/$prefix.nupkg" 'Wrapper' 'LicenseRef-HDF5 AND BSD-2-Clause AND Zlib'
  New-Component 'HDF.PInvoke.Filters' $version "$repoUrl/releases/download/$Tag/$filterPrefix.nupkg" 'Filters' $filterTerms
  New-Component 'HDF5' $native.Hdf5Version "https://github.com/HDFGroup/hdf5/archive/$($native.Hdf5Revision).tar.gz" 'HDF5' 'LicenseRef-HDF5'
  New-Component 'libaec' $native.LibaecVersion "https://github.com/MathisRosenhauer/libaec/archive/$($native.LibaecRevision).tar.gz" 'Libaec' 'BSD-2-Clause'
  New-Component 'zlib' $native.ZlibVersion "https://github.com/HDFGroup/zlib/archive/$($native.ZlibRevision).tar.gz" 'Zlib' 'Zlib'
  foreach ($source in $sources) {
    $id = $source.id.Replace('_', '-')
    $component = New-Component $source.name $source.version $source.url $id $source.license
    $component.checksums = @([ordered]@{ algorithm = 'SHA256'; checksumValue = $source.sha256 })
    $component
  }
)
$components[0].checksums = @([ordered]@{ algorithm = 'SHA256'; checksumValue = (Get-FileHash $packageFile.FullName).Hash.ToLowerInvariant() })
$components[1].checksums = @([ordered]@{ algorithm = 'SHA256'; checksumValue = (Get-FileHash $filterFile.FullName).Hash.ToLowerInvariant() })
$sbom = [ordered]@{
  spdxVersion = 'SPDX-2.3'; dataLicense = 'CC0-1.0'; SPDXID = 'SPDXRef-DOCUMENT'
  name = $prefix; documentNamespace = "$repoUrl/sbom/$Commit/$($components[0].checksums[0].checksumValue)"
  creationInfo = [ordered]@{ created = $created; creators = @('Tool: HDF.PInvoke-prepareRelease') }
  packages = $components
  hasExtractedLicensingInfos = @(
    [ordered]@{ licenseId = 'LicenseRef-HDFPlugins'; extractedText = $terms }
    [ordered]@{ licenseId = 'LicenseRef-HDF5'; extractedText = $coreTerms }
  )
  relationships = @(
    [ordered]@{ spdxElementId = 'SPDXRef-DOCUMENT'; relationshipType = 'DESCRIBES'; relatedSpdxElement = 'SPDXRef-Wrapper' }
    [ordered]@{ spdxElementId = 'SPDXRef-DOCUMENT'; relationshipType = 'DESCRIBES'; relatedSpdxElement = 'SPDXRef-Filters' }
    [ordered]@{ spdxElementId = 'SPDXRef-Filters'; relationshipType = 'DEPENDS_ON'; relatedSpdxElement = 'SPDXRef-Wrapper' }
    [ordered]@{ spdxElementId = 'SPDXRef-Filters'; relationshipType = 'CONTAINS'; relatedSpdxElement = 'SPDXRef-hdf-plugins' }
    [ordered]@{ spdxElementId = 'SPDXRef-hdf-plugins'; relationshipType = 'DYNAMIC_LINK'; relatedSpdxElement = 'SPDXRef-HDF5' }
    foreach ($codec in 'lzf', 'zstd') {
      [ordered]@{ spdxElementId = 'SPDXRef-hdf-plugins'; relationshipType = 'STATIC_LINK'; relatedSpdxElement = "SPDXRef-$codec" }
    }
    [ordered]@{ spdxElementId = 'SPDXRef-Wrapper'; relationshipType = 'CONTAINS'; relatedSpdxElement = 'SPDXRef-HDF5' }
    [ordered]@{ spdxElementId = 'SPDXRef-HDF5'; relationshipType = 'STATIC_LINK'; relatedSpdxElement = 'SPDXRef-Zlib' }
    [ordered]@{ spdxElementId = 'SPDXRef-HDF5'; relationshipType = 'STATIC_LINK'; relatedSpdxElement = 'SPDXRef-Libaec' }
  )
}
$sbom | ConvertTo-Json -Depth 10 | Set-Content "$out/$prefix.spdx.json"
$hashes = foreach ($asset in Get-ChildItem -LiteralPath $out.FullName -File | Sort-Object Name) {
  "$((Get-FileHash $asset.FullName).Hash.ToLowerInvariant())  $($asset.Name)"
}
($hashes -join "`n") + "`n" | Set-Content "$out/SHA256SUMS" -NoNewline
$section.Groups[1].Value.Trim() -replace '\]\(([A-Za-z_]+\.md(?:#[a-z0-9-]+)?)\)', "]($repoUrl/blob/$Tag/Docs/`$1)" | Set-Content "$out/notes.md"
