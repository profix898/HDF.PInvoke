#requires -Version 7.4

<#
.SYNOPSIS
Validates the contents of a finished NuGet archive, without relying on staging files.
.PARAMETER Package
The NuGet archive to validate.
.PARAMETER Filters
Validate the optional Zstandard and LZF package and its dependency on the core.
.PARAMETER RequiredRids
The exact runtime set expected in the archive. Defaults to all supported platforms.
#>
param(
  [Parameter(Mandatory)][string]$Package,
  [switch]$Filters,
  [string[]]$RequiredRids = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$supported = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')
if ($RequiredRids.Count -eq 0 -or @($RequiredRids | Select-Object -Unique).Count -ne $RequiredRids.Count) {
  throw 'Expected a nonempty, unique RID set.'
}

foreach ($rid in $RequiredRids) {
  if ($rid -cnotin $supported) {
    throw "Unsupported RID: $rid"
  }
}

[xml]$pins = Get-Content "$PSScriptRoot/HDF5.props"
$archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).ProviderPath)
try {
  $entries = @{}
  foreach ($entry in $archive.Entries) {
    $name = $entry.FullName
    if ($name.EndsWith('/')) {
      continue
    }
    if ($entries.ContainsKey($name) -or $name.Contains('\') -or $name -match '(^/|//|(^|/)\.{1,2}(/|$))') {
      throw "Invalid or duplicate archive path: $name"
    }

    # NuGet may recognize asset folders case-insensitively. Require canonical paths on every OS.
    if ($name -match '^(lib|runtimes|manifests)/' -and $name -cnotmatch '^(lib|runtimes|manifests)/') {
      throw "Noncanonical package path: $name"
    }
    $entries[$name] = $entry
  }

  # The entry index also catches names that would collide on case-insensitive filesystems.
  function Get-RequiredEntry([string]$Name) {
    if (-not $entries.ContainsKey($Name) -or $entries[$Name].FullName -cne $Name -or $entries[$Name].Length -eq 0) {
      throw "Missing or empty package entry: $Name"
    }

    return $entries[$Name]
  }

  # Dispose the reader between checks so validation never retains an archive stream.
  function Read-EntryText([string]$Name) {
    $reader = [IO.StreamReader]::new((Get-RequiredEntry $Name).Open())
    try {
      return $reader.ReadToEnd()
    } finally {
      $reader.Dispose()
    }
  }
  $id = if ($Filters) { 'HDF.PInvoke.Filters' } else { 'HDF.PInvoke' }
  $docs = if ($Filters) { "$PSScriptRoot/../AddOns/HDF.PInvoke.Filters" } else { "$PSScriptRoot/.." }
  $managed = @("lib/net8.0/$id.dll", "lib/net8.0/$id.xml", "lib/netstandard2.0/$id.dll", "lib/netstandard2.0/$id.xml")
  $targets = @("build/net461/$id.targets", "buildTransitive/net461/$id.targets")
  foreach ($name in $managed + $targets + @('LICENSE.txt', 'README.md', 'HDF5.png', "$id.nuspec")) {
    $null = Get-RequiredEntry $name
  }

  # Validate NuGet selection metadata as well as the presence of both managed assemblies.
  $version = dotnet msbuild "$PSScriptRoot/../Sources/HDF.PInvoke/HDF.PInvoke.csproj" -nologo -getProperty:PackageVersion | Select-Object -Last 1
  [xml]$specification = Read-EntryText "$id.nuspec"
  $metadata = $specification.package.metadata
  if ($metadata.id -cne $id -or $metadata.version -cne $version) {
    throw 'Wrong package identity or version.'
  }
  if ($metadata.license.type -cne 'file' -or $metadata.license.InnerText -cne 'LICENSE.txt' -or $metadata.readme -cne 'README.md') {
    throw 'Wrong package license/readme metadata.'
  }

  $frameworks = @($metadata.dependencies.group | ForEach-Object { $_.targetFramework })
  if ($frameworks.Count -ne 2 -or @(Compare-Object @('net8.0', '.NETStandard2.0') $frameworks -CaseSensitive).Count -ne 0) {
    throw 'Wrong managed framework groups.'
  }

  # Core has no dependencies. Filters must reference only the matching core package.
  if ($metadata.dependencies.dependency -or (!$Filters -and ($metadata.dependencies.group | Where-Object { $_.dependency }))) {
    throw 'Unexpected package dependency.'
  }
  if ($Filters) {
    foreach ($group in $metadata.dependencies.group) {
      if (@($group.dependency).Count -ne 1 -or $group.dependency.id -cne 'HDF.PInvoke' -or $group.dependency.version -cne "[$version]") {
        throw 'Expected a matching HDF.PInvoke dependency for both filter targets.'
      }
    }
  }

  # A ref assembly can override lib/ for compilation, while analyzers and content can change consumers.
  foreach ($name in $entries.Keys) {
    if ($name -match '^(ref|analyzers|content|contentFiles|tools)/' -or ($name -match '\.nuspec$' -and $name -cne "$id.nuspec")) {
      throw "Unexpected package asset: $name"
    }
  }

  foreach ($name in $entries.Keys | Where-Object { $_.StartsWith('lib/') }) {
    if ($name -cnotin $managed) {
      throw "Unexpected managed asset: $name"
    }
  }

  # MSBuild assets are limited to the .NET Framework native-deployment targets.
  foreach ($name in $entries.Keys | Where-Object { $_ -match '^build(Transitive|MultiTargeting)?/' }) {
    if ($name -cnotin $targets) {
      throw "Unexpected build asset: $name"
    }
  }

  # Both packages use the same copy rules for their respective native libraries.
  $source = "$PSScriptRoot/../Sources/HDF.PInvoke/Package/HDF.PInvoke.targets"
  $expectedTargets = (Get-Content -LiteralPath $source -Raw).Replace("`r", '').TrimEnd()
  foreach ($name in $targets) {
    if ((Read-EntryText $name).Replace("`r", '').TrimEnd() -cne $expectedTargets) {
      throw "Native deployment rules differ from the source: $name"
    }
  }

  if ($metadata.icon -cne 'HDF5.png' -or -not $metadata.repository.url -or -not $metadata.repository.commit) {
    throw 'Missing package icon or repository metadata.'
  }

  # Inspect metadata without loading either binding into the PowerShell process.
  foreach ($tfm in 'net8.0', 'netstandard2.0') {
    $expectedFramework = if ($tfm -eq 'net8.0') { '.NETCoreApp,Version=v8.0' } else { '.NETStandard,Version=v2.0' }
    $stream = (Get-RequiredEntry "lib/$tfm/$id.dll").Open()
    $buffer = [IO.MemoryStream]::new()
    try {
      $stream.CopyTo($buffer)
      $buffer.Position = 0
      $pe = [Reflection.PortableExecutable.PEReader]::new($buffer)
      try {
        $reader = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $assembly = $reader.GetAssemblyDefinition()
        if ($reader.GetString($assembly.Name) -cne $id) { throw "Wrong assembly identity for $tfm." }
        $framework = $null
        foreach ($handle in $assembly.GetCustomAttributes()) {
          $attribute = $reader.GetCustomAttribute($handle)
          if ($attribute.Constructor.Kind -ne 'MemberReference') { continue }
          $parent = $reader.GetMemberReference([Reflection.Metadata.MemberReferenceHandle]$attribute.Constructor).Parent
          if ($parent.Kind -ne 'TypeReference') { continue }
          $type = $reader.GetTypeReference([Reflection.Metadata.TypeReferenceHandle]$parent)
          if ($reader.GetString($type.Name) -ceq 'TargetFrameworkAttribute' -and
              $reader.GetString($type.Namespace) -ceq 'System.Runtime.Versioning') {
            $blob = $reader.GetBlobReader($attribute.Value)
            if ($blob.ReadUInt16() -ne 1) { throw "Invalid target framework attribute for $tfm." }
            $framework = $blob.ReadSerializedString()
            break
          }
        }
        if ($framework -cne $expectedFramework) { throw "Wrong target framework for $tfm ($framework)." }
      } finally {
        $pe.Dispose()
      }
    } finally {
      $buffer.Dispose()
      $stream.Dispose()
    }
  }

  foreach ($name in $managed | Where-Object { $_.EndsWith('.xml') }) {
    [xml]$documentation = Read-EntryText $name
    if ($documentation.doc.assembly.name -cne $id -or @($documentation.doc.members.member).Count -eq 0) {
      throw "Invalid API documentation: $name"
    }
    $members = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($member in $documentation.doc.members.member) {
      $key = $member.GetAttribute('name')
      if ([string]::IsNullOrWhiteSpace($key) -or !$members.Add($key)) {
        throw "Missing or duplicate API member identifier in ${name}: $key"
      }
    }
    $undocumented = $documentation.SelectSingleNode('/doc/members/member[not(summary[normalize-space(.) != "" or *] or inheritdoc)]')
    if ($undocumented) {
      throw "Missing API summary in ${name}: $($undocumented.GetAttribute('name'))"
    }
  }
  $expectedReadme = (Get-Content "$docs/README.md" -Raw).Replace("`r", '').TrimEnd()
  if ((Read-EntryText 'README.md').Replace("`r", '').TrimEnd() -cne $expectedReadme) {
    throw 'Package README differs from the repository guide.'
  }
  $expectedLicense = (Get-Content "$docs/LICENSE.txt" -Raw).Replace("`r", '').TrimEnd()
  if ((Read-EntryText 'LICENSE.txt').Replace("`r", '').TrimEnd() -cne $expectedLicense) {
    throw 'Package license differs from the complete repository license.'
  }
  foreach ($name in $entries.Keys | Where-Object { $_ -match '^[^/]+\.md$' -and $_ -ne 'README.md' }) {
    throw "Unexpected package documentation: $name"
  }
  $actualRids = @($entries.Keys | Where-Object { $_.StartsWith('runtimes/') } | ForEach-Object { $_.Split('/')[1] } | Sort-Object -Unique -CaseSensitive)
  if (@(Compare-Object $RequiredRids $actualRids -CaseSensitive).Count -ne 0) {
    throw "Package runtime set differs: expected $RequiredRids; found $actualRids"
  }
  $actualManifestRids = @($entries.Keys | Where-Object { $_.StartsWith('manifests/') } | ForEach-Object { $_.Split('/')[1] } | Sort-Object -Unique -CaseSensitive)
  if (@(Compare-Object $RequiredRids $actualManifestRids -CaseSensitive).Count -ne 0) {
    throw "Package manifest set differs: expected $RequiredRids; found $actualManifestRids"
  }
  foreach ($rid in $RequiredRids) {
    $prefix = "runtimes/$rid/native/"
    if ($Filters) {
      $manifestPath = "manifests/$rid/sha256.txt"
      $lines = (Read-EntryText $manifestPath).TrimEnd() -split '\r?\n'
      if ($lines.Count -ne 2) { throw "Incomplete filter manifest: $rid" }

      $allowed = @($manifestPath)
      foreach ($codec in 'lzf', 'zstd') {
        $plugin = if ($rid.StartsWith('win-')) { "H5Z$codec.dll" } elseif ($rid.StartsWith('osx-')) { "libH5Z$codec.dylib" } else { "libH5Z$codec.so" }
        $allowed += "$prefix$plugin"
        $stream = (Get-RequiredEntry "$prefix$plugin").Open()
        try {
          $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)).ToLowerInvariant()
        } finally { $stream.Dispose() }
        if ("$hash  $plugin" -cnotin $lines) { throw "Filter hash mismatch: $rid/$plugin" }
      }
      foreach ($path in $entries.Keys | Where-Object { $_ -like "runtimes/$rid/*" -or $_ -like "manifests/$rid/*" }) {
        if ($path -cnotin $allowed) { throw "Unexpected filter asset: $path" }
      }
      continue
    }
    $manifestPath = "manifests/$rid/build-info.json"
    $manifest = Read-EntryText $manifestPath | ConvertFrom-Json
    if ($manifest.rid -cne $rid -or $manifest.hdf5Version -ne $pins.Project.PropertyGroup.Hdf5Version -or
      $manifest.hdf5Revision -ne $pins.Project.PropertyGroup.Hdf5Revision -or
      $manifest.zlibRevision -ne $pins.Project.PropertyGroup.ZlibRevision -or
      $manifest.libaecRevision -ne $pins.Project.PropertyGroup.LibaecRevision) {
      throw "Wrong source pin: $rid"
    }
    # PowerShell membership converts numeric strings and booleans. Require a JSON integer.
    $level = $manifest.upstreamTests.expressLevel
    if ($manifest.configuration -cne 'Release' -or ![object]::Equals($manifest.upstreamTests.passed, $true) -or
        ($level -isnot [long] -and $level -isnot [int]) -or $level -notin @(0, 1)) {
      throw "Unverified native suite: $rid"
    }
    foreach ($feature in @('highLevel', 'deflate', 'threadSafe', 'mpi', 'szip')) {
      $expected = $feature -in @('highLevel', 'deflate', 'szip')
      if (![object]::Equals($manifest.features.$feature, $expected)) {
        throw "Unexpected native feature $feature for $rid (expected $expected)."
      }
    }
    $libraries = if ($rid.StartsWith('win-')) { @('hdf5.dll', 'hdf5_hl.dll') }
    elseif ($rid.StartsWith('linux-')) { @('libhdf5.so', 'libhdf5_hl.so') }
    else { @('libhdf5.dylib', 'libhdf5_hl.dylib') }
    if ($rid -in @('linux-x64', 'linux-arm64') -and (-not $manifest.glibc -or [version]$manifest.glibc -lt [version]'2.0' -or [version]$manifest.glibc -gt [version]'2.28')) {
      throw "Missing or unsupported glibc version (expected 2.0 through 2.28): $rid"
    }
    $allowed = @()
    foreach ($name in $libraries) {
      if ($name -cnotin $manifest.files.name) {
        throw "Required library absent from manifest: $rid/$name"
      }
    }
    $seen = @{}
    foreach ($file in $manifest.files) {
      if ($file.name -cnotin $libraries -or $seen.ContainsKey($file.name)) {
        throw "Unexpected native file: $rid/$($file.name)"
      }

      $seen[$file.name] = $true
      $name = $prefix + $file.name
      $stream = (Get-RequiredEntry $name).Open()
      try {
        $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))
      } finally {
        $stream.Dispose()
      }
      if ($hash -ne $file.sha256) {
        throw "Archive native hash mismatch: $rid/$($file.name)"
      }
      $allowed += $name
    }
    foreach ($name in $entries.Keys | Where-Object { $_.StartsWith("runtimes/$rid/") }) {
      if ($name -cnotin $allowed) {
        throw "Unverified runtime entry: $name"
      }
    }
    foreach ($name in $entries.Keys | Where-Object { $_.StartsWith("manifests/$rid/") }) {
      if ($name -cne $manifestPath) {
        throw "Unverified manifest entry: $name"
      }
    }
  }
  Write-Information "PASS: $id archive contains verified managed assets and exactly $($RequiredRids.Count) native runtimes" -InformationAction Continue
} finally {
  $archive.Dispose()
}
