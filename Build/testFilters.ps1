#requires -Version 7.4
<#
.SYNOPSIS
Installs the optional filter package from the local feed into clean consumer applications.
.PARAMETER Rid
Runtime identifier for the current process architecture; defaults to the host.
#>
param([string]$Rid)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$hostRid = & "$PSScriptRoot/getHostRid.ps1"
if (-not $Rid) {
  $Rid = $hostRid
}

if ($Rid -cne $hostRid) {
  throw 'Filter consumers must run on the target architecture.'
}

$version = dotnet msbuild "$PSScriptRoot/../AddOns/HDF.PInvoke.Filters" -nologo -getProperty:PackageVersion | Select-Object -Last 1
$feed = [Security.SecurityElement]::Escape("$PSScriptRoot/Artifacts/packages")
$work = Join-Path $PSScriptRoot "Artifacts/filter-consumer/$Rid/$([guid]::NewGuid().ToString('N'))"

# Keep NativeAOT linker inputs below the Windows path limit even in nested checkouts.
$cache = New-Item -ItemType Directory -Path "$PSScriptRoot/Artifacts/nuget/$([IO.Path]::GetRandomFileName())"

$scenarios = @('net8.0', 'modern', 'legacy', 'aot')
if ($IsWindows) {
  $scenarios += 'net462', 'net481'
  if ($Rid -eq 'win-x64') { $scenarios += 'net472', 'net48', 'net462-rid', 'net481-rid' }
} elseif ($Rid -eq 'linux-x64') {
  $scenarios += 'net462', 'net472'
}

$saved = $env:HDF5_NATIVE_PATH
try {
  $env:HDF5_NATIVE_PATH = $null
  foreach ($scenario in $scenarios) {
    $isFramework = $scenario.StartsWith('net4')
    $explicitRid = $scenario.EndsWith('-rid')

    $dir = New-Item -ItemType Directory -Force "$work/$scenario"
    Copy-Item "$PSScriptRoot/../Tests/PackageConsumers/Filters/Consumer.csproj", "$PSScriptRoot/../Tests/PackageConsumers/Filters/Program.cs" -Destination $dir
    @"
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$feed" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="HDF.PInvoke" /><package pattern="HDF.PInvoke.Filters" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content "$dir/NuGet.Config"

    $options = @("-p:FilterVersion=$version", "-p:RestorePackagesPath=$($cache.FullName)", "-p:RestoreConfigFile=$dir/NuGet.Config")
    if ($isFramework) {
      $platform = if ($Rid -eq 'win-arm64') { 'ARM64' } else { 'x64' }
      $framework = $scenario.Split('-')[0]
      $options += @("-p:FilterFramework=$framework", "-p:PlatformTarget=$platform")

      # Clear the inferred Windows RID in scenarios that exercise the package copy targets.
      if ($explicitRid) {
        $options += @('-r', $Rid)
      } else {
        $options += '-p:RuntimeIdentifier='
      }
    } else {
      $options += @('-r', $Rid)
      # Exercise the minimum runtime even when only a newer SDK is installed.
      if ($scenario -eq 'net8.0') { $options += @('-p:FilterFramework=net8.0', '-p:LangVersion=12.0', '--self-contained') }
      if ($scenario -eq 'legacy') { $options += '-p:LegacyFilters=true' }
      if ($scenario -eq 'aot') { $options += @('-p:PublishAot=true', '-p:DefineConstants=NATIVE_AOT') }
    }

    dotnet publish "$dir/Consumer.csproj" -c Release -o "$dir/out" @options

    # A direct Filters reference must also deploy the transitive core in the expected layout.
    if ($isFramework -and $IsWindows) {
      $native = if ($explicitRid) { "$dir/out" } else { "$dir/out/runtimes/$Rid/native" }
      foreach ($file in 'hdf5.dll', 'hdf5_hl.dll', 'H5Zzstd.dll', 'H5Zlzf.dll') {
        if (!(Test-Path "$native/$file")) { throw "$scenario failed to deploy $file." }
      }
    }

    if ($isFramework -and $IsLinux) {
      mono "$dir/out/Consumer.exe"
    } elseif ($scenario -in @('modern', 'legacy')) {
      dotnet "$dir/out/Consumer.dll"
    } elseif ($IsWindows) {
      & "$dir/out/Consumer.exe"
    } else {
      & "$dir/out/Consumer"
    }
  }
} finally {
  $env:HDF5_NATIVE_PATH = $saved
}
