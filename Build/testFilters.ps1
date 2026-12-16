#requires -Version 7.4
<#
.SYNOPSIS
Installs the optional filter package from the local feed into clean consumer applications.
#>
param([Parameter(Mandatory)][string]$Rid)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$version = dotnet msbuild "$PSScriptRoot/../AddOns/HDF.PInvoke.Filters" -nologo -getProperty:PackageVersion | Select-Object -Last 1
$feed = [Security.SecurityElement]::Escape("$PSScriptRoot/Artifacts/packages")
$work = Join-Path $PSScriptRoot "Artifacts/filter-consumer/$Rid/$([guid]::NewGuid().ToString('N'))"
$scenarios = @('modern', 'legacy', 'aot')
if ($IsWindows -or $Rid -eq 'linux-x64') { $scenarios += 'framework' }
$saved = $env:HDF5_NATIVE_PATH
try {
  $env:HDF5_NATIVE_PATH = $null
  foreach ($scenario in $scenarios) {
    $dir = New-Item -ItemType Directory -Force "$work/$scenario"
    Copy-Item "$PSScriptRoot/../Tests/PackageConsumer/Filters/Consumer.csproj", "$PSScriptRoot/../Tests/PackageConsumer/Filters/Program.cs" -Destination $dir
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
    $options = @("-p:FilterVersion=$version", "-p:RestorePackagesPath=$work/packages", "-p:RestoreConfigFile=$dir/NuGet.Config")
    if ($scenario -eq 'framework') {
      $platform = if ($Rid -eq 'win-arm64') { 'ARM64' } else { 'x64' }
      $options += @('-p:FilterFramework=net472', '-p:RuntimeIdentifier=', "-p:PlatformTarget=$platform")
    } else {
      $options += @('-r', $Rid)
      if ($scenario -eq 'legacy') { $options += '-p:LegacyFilters=true' }
      if ($scenario -eq 'aot') { $options += @('-p:PublishAot=true', '-p:DefineConstants=NATIVE_AOT') }
    }
    dotnet publish "$dir/Consumer.csproj" -c Release -o "$dir/out" @options
    if ($scenario -eq 'framework' -and $IsLinux) {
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
