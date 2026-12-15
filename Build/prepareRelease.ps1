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

$archive = [IO.Compression.ZipFile]::OpenRead($packageFile.FullName)
$symbols = [IO.Compression.ZipFile]::OpenRead($symbolFile.FullName)
try {
  # Use the package timestamp so retries with the same input reproduce the inventory.
  $created = $archive.GetEntry('HDF.PInvoke.nuspec').LastWriteTime.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ')
  foreach ($zip in @($archive, $symbols)) {
    [xml]$spec = [Text.Encoding]::UTF8.GetString((Read-Asset $zip 'HDF.PInvoke.nuspec')).TrimStart([char]0xfeff)
    $metadata = $spec.package.metadata
    if ($metadata.id -cne 'HDF.PInvoke' -or $metadata.version -cne $version -or
      $metadata.repository.commit -cne $Commit -or $metadata.repository.url -ne $repoUrl) {
      throw 'Release package identity, version, repository or commit differs from the tag build.'
    }
  }

  # Pair each portable PDB with the CodeView identifier embedded in its assembly.
  foreach ($tfm in 'net8.0', 'netstandard2.0') {
    $dll = Read-Asset $archive "lib/$tfm/HDF.PInvoke.dll"
    $pdb = Read-Asset $symbols "lib/$tfm/HDF.PInvoke.pdb"
    $pe = [Reflection.PortableExecutable.PEReader]::new([IO.MemoryStream]::new($dll))
    $provider = [Reflection.Metadata.MetadataReaderProvider]::FromPortablePdbStream([IO.MemoryStream]::new($pdb))
    try {
      $reader = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
      $assembly = $reader.GetAssemblyDefinition()
      if ($assembly.Version.ToString() -ne "$family.0.0") { throw "Wrong assembly version for $tfm" }
      $codeView = @($pe.ReadDebugDirectory() | Where-Object Type -eq CodeView)
      $id = [Reflection.Metadata.BlobContentId]::new($provider.GetMetadataReader().DebugMetadataHeader.Id)
      if ($codeView.Count -ne 1 -or $pe.ReadCodeViewDebugDirectoryData($codeView[0]).Guid -ne $id.Guid -or $codeView[0].Stamp -ne $id.Stamp) {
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

  $out = New-Item -ItemType Directory -Path $OutputDirectory -ErrorAction Stop
  Copy-Item -LiteralPath $packageFile.FullName, $symbolFile.FullName -Destination $out.FullName
  $manifests = [IO.Compression.ZipFile]::Open("$out/native-build-manifests.zip", 'Create')
  try {
    foreach ($entry in $archive.Entries | Where-Object FullName -like 'manifests/*/build-info.json') {
      $dest = $manifests.CreateEntry($entry.FullName)
      $dest.LastWriteTime = $entry.LastWriteTime
      $stream = $dest.Open()
      try { $stream.Write((Read-Asset $archive $entry.FullName)) } finally { $stream.Dispose() }
    }
  } finally { $manifests.Dispose() }
} finally {
  $archive.Dispose()
  $symbols.Dispose()
}

# SPDX describes the distributed components. Per-RID binary hashes are in the manifests.
function New-Component($Name, $Version, $Source, $Id) {
  return [ordered]@{
    SPDXID = "SPDXRef-$Id"; name = $Name; versionInfo = $Version; downloadLocation = $Source
    filesAnalyzed = $false; licenseConcluded = 'NOASSERTION'; licenseDeclared = 'NOASSERTION'; copyrightText = 'NOASSERTION'
  }
}
$components = @(
  New-Component 'HDF.PInvoke' $version "$repoUrl/releases/download/$Tag/$prefix.nupkg" 'Wrapper'
  New-Component 'HDF5' $native.Hdf5Version "https://github.com/HDFGroup/hdf5/archive/$($native.Hdf5Revision).tar.gz" 'HDF5'
  New-Component 'zlib' $native.ZlibVersion "https://github.com/HDFGroup/zlib/archive/$($native.ZlibRevision).tar.gz" 'Zlib'
)
$components[0].checksums = @([ordered]@{ algorithm = 'SHA256'; checksumValue = (Get-FileHash $packageFile.FullName).Hash.ToLowerInvariant() })
$sbom = [ordered]@{
  spdxVersion = 'SPDX-2.3'; dataLicense = 'CC0-1.0'; SPDXID = 'SPDXRef-DOCUMENT'
  name = $prefix; documentNamespace = "$repoUrl/sbom/$Commit/$($components[0].checksums[0].checksumValue)"
  creationInfo = [ordered]@{ created = $created; creators = @('Tool: HDF.PInvoke-prepareRelease') }
  packages = $components
  relationships = @(
    [ordered]@{ spdxElementId = 'SPDXRef-DOCUMENT'; relationshipType = 'DESCRIBES'; relatedSpdxElement = 'SPDXRef-Wrapper' }
    [ordered]@{ spdxElementId = 'SPDXRef-Wrapper'; relationshipType = 'CONTAINS'; relatedSpdxElement = 'SPDXRef-HDF5' }
    [ordered]@{ spdxElementId = 'SPDXRef-HDF5'; relationshipType = 'STATIC_LINK'; relatedSpdxElement = 'SPDXRef-Zlib' }
  )
}
$sbom | ConvertTo-Json -Depth 10 | Set-Content "$out/$prefix.spdx.json"
$hashes = foreach ($asset in Get-ChildItem -LiteralPath $out.FullName -File | Sort-Object Name) {
  "$((Get-FileHash $asset.FullName).Hash.ToLowerInvariant())  $($asset.Name)"
}
($hashes -join "`n") + "`n" | Set-Content "$out/SHA256SUMS" -NoNewline
$section.Groups[1].Value.Trim() -replace '\]\(([A-Za-z_]+\.md)\)', "]($repoUrl/blob/$Tag/Docs/`$1)" | Set-Content "$out/notes.md"
