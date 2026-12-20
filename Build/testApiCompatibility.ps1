#requires -Version 7.4

<#
.SYNOPSIS
Checks both managed targets against the pinned public release without loading HDF5.
.PARAMETER PackageDirectory
Directory containing the two freshly built archives.
.PARAMETER BaselineDirectory
Optional local source for the pinned reference archives. Defaults to GitHub Releases.
#>
[CmdletBinding()]
param(
  [string]$PackageDirectory = "$PSScriptRoot/Artifacts/packages",
  [string]$BaselineDirectory
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$version = '2.3.0-beta.4'
$hashes = @{
  'HDF.PInvoke' = '6ddc67b0069348c0721f0c965565bf82736fc59ecf6e43ff710ccc342b00fe44'
  'HDF.PInvoke.Filters' = 'c12e27147398d7d7d6623160e8ec85cd477d0dbe199895e92661b7c83d29df4c'
}

function Export-Assembly([string]$Package, [string]$Target, [string]$Id, [string]$Directory) {
  $archive = [IO.Compression.ZipFile]::OpenRead($Package)
  try {
    $entry = $archive.GetEntry("lib/$Target/$Id.dll")
    if (!$entry) { throw "$Package lacks $Target/$Id.dll" }
    $path = Join-Path $Directory "$Target/$Id.dll"
    [void][IO.Directory]::CreateDirectory((Split-Path $path))
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $path)
    return $path
  } finally {
    $archive.Dispose()
  }
}

# ApiCompat compares signatures. Also guard enum values and the ordered wire representation of structs.
function Get-Layout([string]$Path) {
  $context = [Runtime.Loader.AssemblyLoadContext]::new('Layout', $true)
  try {
    $stream = [IO.File]::OpenRead($Path)
    try {
      $assembly = $context.LoadFromStream($stream)
    } finally {
      $stream.Dispose()
    }
    $contract = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($type in $assembly.GetExportedTypes()) {
      if (!$type.IsValueType) { continue }
      $name = $type.FullName
      if ($type.IsEnum) {
        $contract[$name] = $type.GetEnumUnderlyingType().FullName
        foreach ($field in $type.GetFields('Public,Static')) {
          $contract["$name.$($field.Name)"] = $field.GetRawConstantValue().ToString()
        }
      } else {
        $layout = $type.StructLayoutAttribute
        $fields = foreach ($field in $type.GetFields('Public,NonPublic,Instance')) {
          $offset = $field.GetCustomAttributes([Runtime.InteropServices.FieldOffsetAttribute], $false)
          $label = if ($field.IsPublic) { $field.Name } else { '-' }
          "$label/$($field.FieldType.FullName)/$($offset.Value)"
        }
        $contract[$name] = "$($layout.Value)/$($layout.Pack)/$($layout.Size)/$($layout.CharSet)/$($fields -join ',')"
      }
    }
    return $contract
  } finally {
    $context.Unload()
  }
}

# Check both candidates before fetching either baseline. Old packages may coexist in the output directory.
$candidateVersion = dotnet msbuild "$PSScriptRoot/../Sources/HDF.PInvoke/HDF.PInvoke.csproj" -nologo -getProperty:PackageVersion | Select-Object -Last 1
if (!$candidateVersion) { throw 'Missing candidate package version.' }
$candidates = @{}
foreach ($id in $hashes.Keys) {
  $path = Join-Path $PackageDirectory "$id.$candidateVersion.nupkg"
  if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing API candidate: $path" }
  $archive = [IO.Compression.ZipFile]::OpenRead((Get-Item -LiteralPath $path).FullName)
  try {
    $spec = @($archive.Entries | Where-Object FullName -Like '*.nuspec')
    if ($spec.Count -ne 1 -or $spec[0].FullName -cne "$id.nuspec") { throw "Invalid API candidate manifest: $path" }
    $stream = $spec[0].Open()
    try {
      $specification = [xml]::new()
      $specification.Load($stream)
      $metadata = $specification.package.metadata
    } finally {
      $stream.Dispose()
    }
    if ($metadata.id -cne $id -or $metadata.version -cne $candidateVersion) { throw "Wrong API candidate identity: $path" }
    $candidates[$id] = $path
  } finally {
    $archive.Dispose()
  }
}

$temp = [IO.Directory]::CreateTempSubdirectory('hdf-api-').FullName
try {
  foreach ($id in $hashes.Keys) {
    $file = "$id.$version.nupkg"
    if ($BaselineDirectory) {
      $source = (Resolve-Path -LiteralPath (Join-Path $BaselineDirectory $file)).Path
    } else {
      $source = Join-Path $temp $file
      Invoke-WebRequest "https://github.com/profix898/HDF.PInvoke/releases/download/v$version/$file" -OutFile $source -MaximumRetryCount 2
    }
    if ((Get-FileHash $source -Algorithm SHA256).Hash -ne $hashes[$id]) { throw "Invalid checksum for $file" }

    foreach ($target in 'netstandard2.0', 'net8.0') {
      $left = Export-Assembly $source $target $id "$temp/baseline"
      $right = Export-Assembly $candidates[$id] $target $id "$temp/candidate"
      dotnet msbuild "$PSScriptRoot/../Tools/ApiCompatibility.proj" -nologo -t:CheckApi "-p:Baseline=$left" "-p:Candidate=$right"
      $before = Get-Layout $left
      $after = Get-Layout $right
      foreach ($key in $before.Keys) {
        if ($before[$key] -cne $after[$key]) { throw "Incompatible $target layout or value for $key ($($before[$key]) -> $($after[$key]))" }
      }
      Write-Host "PASS: $id $target public API and layout against $version"
    }
  }
} finally {
  Remove-Item -LiteralPath $temp -Recurse -Force
}
