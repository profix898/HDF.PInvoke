#requires -Version 7.4
<#
.SYNOPSIS
Checks stable NuGet.org packages against the approved archives, allowing repository signing.
.PARAMETER Package
Approved core and Filters archives, in publication order.
.PARAMETER BeforePush
Allow missing packages during preflight. After upload, wait for the feed to index them.
#>
param(
  [Parameter(Mandatory)][string[]]$Package,
  [switch]$BeforePush
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

function Get-Payload([string]$Path) {
  $archive = [IO.Compression.ZipFile]::OpenRead($Path)
  try {
    $entries = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($entry in $archive.Entries) {
      # NuGet.org adds a repository signature. Verify it separately from the approved payload.
      if ($entry.FullName -ceq '.signature.p7s') { continue }
      $stream = $entry.Open()
      try {
        $entries.Add($entry.FullName, [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)))
      } finally {
        $stream.Dispose()
      }
    }
    return $entries
  } finally {
    $archive.Dispose()
  }
}

$temp = [IO.Directory]::CreateTempSubdirectory('hdf-published-')
try {
  foreach ($path in $Package) {
    $file = Get-Item -LiteralPath $path
    if ($file.Name -cnotmatch '^(HDF\.PInvoke(?:\.Filters)?)\.(\d+\.\d+\.\d+)\.nupkg$') {
      throw "Expected a stable HDF.PInvoke package: $path"
    }
    $id = $Matches[1].ToLowerInvariant()
    $version = $Matches[2]
    $url = "https://api.nuget.org/v3-flatcontainer/$id/$version/$id.$version.nupkg"
    $download = Join-Path $temp.FullName $file.Name
    $deadline = [DateTime]::UtcNow.AddMinutes(5)
    do {
      $response = Invoke-WebRequest $url -OutFile $download -PassThru -SkipHttpErrorCheck -OperationTimeoutSeconds 60
      if ($response.StatusCode -eq 200) { break }
      if ($response.StatusCode -ne 404) { throw "NuGet.org returned HTTP $($response.StatusCode) for $url" }
      if ($BeforePush) { break }
      if ([DateTime]::UtcNow -ge $deadline) { throw "Package unavailable after upload: $url" }
      Start-Sleep -Seconds 15
    } while ($true)
    if ($response.StatusCode -eq 404) { continue }

    dotnet nuget verify --all $download
    $expected = Get-Payload $file.FullName
    $actual = Get-Payload $download
    if ($expected.Count -ne $actual.Count) { throw "Published file count differs for $id." }
    foreach ($name in $expected.Keys) {
      if ($actual[$name] -cne $expected[$name]) { throw "Published content differs for $id at $name." }
    }
    Write-Host "Verified NuGet.org payload for $id $version"
  }
} finally {
  $temp.Delete($true)
}
