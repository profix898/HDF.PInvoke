#requires -Version 7.4

<#
.SYNOPSIS
Verifies the built NuGet package through a clean consumer application.
.DESCRIPTION
Uses an isolated package cache and tests published native loading, assembly
load contexts, transitive .NET Standard type forwarding, and NativeAOT publishing.
Unix publish directories are read-only during execution.
.PARAMETER Rid
Runtime identifier for the published consumer.
.PARAMETER Framework
Consumer framework. .NET 8 is published self-contained so its actual runtime is tested.
.PARAMETER Legacy
Force the .NET Standard asset in a modern consumer to test legacy loading on Unix.
.PARAMETER Aot
Publish a reflection-free NativeAOT consumer and a transitive .NET Standard 2.0 library.
.PARAMETER Bundle
Publish a fully trimmed single-file JIT consumer with native libraries beside the app or extracted from the bundle.
.PARAMETER NoRuntimeIdentifier
Build an AnyCPU .NET Framework consumer without a runtime identifier, relying on the package's
MSBuild targets to deploy the Windows native libraries.
.PARAMETER FrameworkDefaults
Test a direct Framework package reference using the SDK defaults for platform and runtime identifier.
.PARAMETER RollForward
Run the framework-dependent consumer on the newest installed .NET major version.
.PARAMETER BuildOnly
Restores and publishes without executing the consumer on this host.
#>
param(
  [Parameter(Mandatory)][ValidateSet('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'linux-musl-arm64', 'osx-arm64')][string]$Rid,
  [ValidateSet('net8.0', 'net10.0', 'net462', 'net472', 'net48', 'net481')][string]$Framework = 'net8.0',
  [switch]$Legacy,
  [switch]$Aot,
  [ValidateSet('SideBySide', 'Extract')][string]$Bundle,
  [switch]$NoRuntimeIdentifier,
  [switch]$FrameworkDefaults,
  [ValidateSet("AnyCPU", "x64", "ARM64")][string]$FrameworkPlatform = "AnyCPU",
  [switch]$RollForward,
  [switch]$BuildOnly
)

$ErrorActionPreference = 'Stop'
# Treat a failing native build or test process as a terminating PowerShell error.
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot -Parent

$version = dotnet msbuild "$root/Sources/HDF.PInvoke/HDF.PInvoke.csproj" -nologo -getProperty:PackageVersion | Select-Object -Last 1

$isFramework = $Framework.StartsWith('net4')
if ($isFramework -and $Rid -notin @('win-x64', 'win-arm64', 'linux-x64')) {
  throw 'Framework package validation requires Windows x64/ARM64 or Linux x64 Mono.'
}

if (($Aot -or $Bundle) -and ($Legacy -or $isFramework -or ($Aot -and $Bundle))) {
  throw 'NativeAOT and single-file validation require a modern consumer and mutually exclusive publish modes.'
}

if ($FrameworkDefaults -and (!$isFramework -or !$Rid.StartsWith('win-') -or !$NoRuntimeIdentifier)) {
  throw '-FrameworkDefaults requires a Windows .NET Framework consumer without a supplied RID.'
}

if ($NoRuntimeIdentifier -and !$isFramework) {
  throw '-NoRuntimeIdentifier applies to .NET Framework consumers.'
}

if ($RollForward -and ($Aot -or $Bundle -or $Framework -ne 'net10.0')) {
  throw '-RollForward applies to framework-dependent net10.0 consumers.'
}

if (-not $BuildOnly) {
  $hostRid = & "$PSScriptRoot/getHostRid.ps1"
  if ($Rid -cne $hostRid) {
    throw 'Run consumers on the target architecture, or use -BuildOnly.'
  }
}

$selfContained = if ($Aot -or $Bundle -or $Framework -eq 'net8.0') { 'true' } else { 'false' }
$reference = "<PackageReference Include='HDF.PInvoke' Version='[$version]' />"
if ($Legacy -and !$isFramework) {
  $reference = @"
<PackageReference Include="HDF.PInvoke" Version="[$version]" GeneratePathProperty="true" ExcludeAssets="compile;runtime" />
    <Reference Include="HDF.PInvoke">
      <HintPath>`$(PkgHDF_PInvoke)/lib/netstandard2.0/HDF.PInvoke.dll</HintPath>
    </Reference>
"@
}

if ($isFramework) {
  $reference += "`n    <PackageReference Include='Microsoft.NETFramework.ReferenceAssemblies' Version='1.0.3' PrivateAssets='all' />"
}

$work = Join-Path $PSScriptRoot "Artifacts/package-consumer/$Rid/$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force $work | Out-Null

# Keep NativeAOT linker inputs below the Windows path limit even in nested checkouts.
$cache = New-Item -ItemType Directory -Path "$PSScriptRoot/Artifacts/nuget/$([IO.Path]::GetRandomFileName())"
$xmlCache = [Security.SecurityElement]::Escape($cache.FullName)
$xmlFeed = [Security.SecurityElement]::Escape("$PSScriptRoot/Artifacts/packages")
if ($Aot -or $Bundle -or ($isFramework -and !$FrameworkDefaults)) {
  New-Item -ItemType Directory -Force "$work/BridgeLib" | Out-Null
  $bridgeXml = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
    <RestorePackagesWithLockFile>false</RestorePackagesWithLockFile>
    <RestorePackagesPath>$xmlCache</RestorePackagesPath>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="HDF.PInvoke" Version="[$version]" />
  </ItemGroup>
</Project>
"@
  [IO.File]::WriteAllText("$work/BridgeLib/BridgeLib.csproj", $bridgeXml)
  Copy-Item "$root/Tests/PackageConsumers/TransitiveBridge.cs" "$work/BridgeLib/TransitiveBridge.cs"
  $reference = $reference.Replace("<PackageReference Include='HDF.PInvoke' Version='[$version]' />", '')
  $reference += "`n    <Compile Remove='BridgeLib/**/*.cs' />`n    <ProjectReference Include='BridgeLib/BridgeLib.csproj' />"
}

# Prefer the explicit legacy HintPath over the modern asset during validation.
$searchPaths = if ($Legacy -and !$isFramework) { '<AssemblySearchPaths>{HintPathFromItem};{RawFileName}</AssemblySearchPaths>' } else { '' }
$aotProps = if ($Aot) { "<PublishAot>true</PublishAot>`n    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>`n    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>" } else { "<SelfContained>$selfContained</SelfContained>`n    <UseAppHost>$selfContained</UseAppHost>" }

if ($Bundle) {
  $extract = ($Bundle -eq 'Extract').ToString().ToLowerInvariant()
  $aotProps += "<DefineConstants>`$(DefineConstants);BUNDLED_JIT</DefineConstants><PublishSingleFile>true</PublishSingleFile><PublishTrimmed>true</PublishTrimmed><TrimMode>full</TrimMode><IncludeNativeLibrariesForSelfExtract>$extract</IncludeNativeLibrariesForSelfExtract><AllowUnsafeBlocks>true</AllowUnsafeBlocks><TreatWarningsAsErrors>true</TreatWarningsAsErrors>"
}

# Simulate the target OS when cross-building a RID-less Framework application.
$platformOverride = if ($BuildOnly -and $NoRuntimeIdentifier) {
  $platformName = if ($Rid.StartsWith('win-')) { 'Windows' } else { 'Linux' }
  "<HdfPInvokeNativePlatform>$platformName</HdfPInvokeNativePlatform>"
}
$platformTarget = if ($NoRuntimeIdentifier) {
  $FrameworkPlatform
} elseif ($isFramework -and $Rid -eq 'win-arm64') {
  'ARM64'
} elseif ($Rid -eq 'win-x64' -and -not $Aot) {
  'x64'
} else {
  'AnyCPU'
}

$xml = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$Framework</TargetFramework>
    <LangVersion>$(if ($Framework -eq 'net8.0') { '12.0' } else { '13.0' })</LangVersion>
    $platformOverride
    <Prefer32Bit>false</Prefer32Bit>
    <PlatformTarget>$platformTarget</PlatformTarget>
    <OutputType>Exe</OutputType>
    $aotProps
    $searchPaths
    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
    <RestorePackagesWithLockFile>false</RestorePackagesWithLockFile>
    <RestorePackagesPath>$xmlCache</RestorePackagesPath>
  </PropertyGroup>
  <ItemGroup>
    $reference
  </ItemGroup>
</Project>
"@
if ($FrameworkDefaults) {
  $xml = $xml -replace '(?m)^\s*<(Prefer32Bit|PlatformTarget)>[^\r\n]*\r?\n', ''
  Copy-Item "$root/Tests/PackageConsumers/TransitiveBridge.cs" "$work/TransitiveBridge.cs"
}
[IO.File]::WriteAllText("$work/Consumer.csproj", $xml)
Copy-Item "$root/Tests/HDF.PInvoke.LoaderTests/LoaderRecovery.cs" -Destination $work
if ($Aot -or $Bundle) {
  Copy-Item "$root/Tests/PackageConsumers/AotProgram.cs" "$work/Program.cs"
} elseif ($isFramework) {
  Copy-Item "$root/Tests/PackageConsumers/FrameworkProgram.cs" "$work/Program.cs"
} else {
  Copy-Item "$root/Tests/HDF.PInvoke.LoaderTests/Program.cs", "$root/Tests/HDF.PInvoke.LoaderTests/LoaderScenarios.cs" -Destination $work
}

$nuget = @"
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$xmlFeed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="HDF.PInvoke" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@
[IO.File]::WriteAllText("$work/NuGet.Config", $nuget)

$libraries = if ($Rid.StartsWith('win-')) { 'hdf5.dll', 'hdf5_hl.dll' }
elseif ($Rid.StartsWith('osx-')) { 'libhdf5.dylib', 'libhdf5_hl.dylib' }
else { 'libhdf5.so', 'libhdf5_hl.so' }

if ($NoRuntimeIdentifier) {
  # The SDK infers win-x64 for desktop projects with an explicit PlatformTarget. Exercise true RID-less deployment.
  [string[]]$ridOverride = if ($FrameworkDefaults) { @() } else { @('-p:RuntimeIdentifier=') }
  dotnet restore "$work/Consumer.csproj" @ridOverride --configfile "$work/NuGet.Config"
  dotnet publish "$work/Consumer.csproj" @ridOverride -c Release --no-restore -o "$work/publish"
  foreach ($name in $libraries) {
    if (-not (Test-Path "$work/publish/runtimes/$Rid/native/$name")) {
      throw "Package targets did not deploy runtimes/$Rid/native/$name."
    }
  }
  if ($FrameworkPlatform -ne 'AnyCPU') {
    $other = if ($FrameworkPlatform -eq 'x64') { 'arm64' } else { 'x64' }
    if (Get-ChildItem "$work/publish/runtimes" -Directory -Filter "*-$other") { throw "Unexpected $other native assets." }
  }
} else {
  dotnet restore "$work/Consumer.csproj" -r $Rid --configfile "$work/NuGet.Config"
  $publishArgs = @('publish', "$work/Consumer.csproj", '-c', 'Release', '-r', $Rid, '--no-restore', '-o', "$work/publish")
  if (-not $Aot) { $publishArgs += @('--self-contained', $selfContained) }
  dotnet @publishArgs

  # Fail on missing package assets even if a system-wide HDF5 installation is available.
  foreach ($name in $libraries) {
    if ($Bundle -eq 'Extract') {
      if (Get-ChildItem "$work/publish" -Recurse -File -Filter $name) {
        throw "$name should be embedded in the single-file application."
      }
    } elseif (!(Test-Path -LiteralPath "$work/publish/$name" -PathType Leaf)) {
      throw "Missing $Rid native asset: $name"
    }
  }
}

if (Get-ChildItem "$work/publish" -Recurse -Filter 'build-info.json' -ErrorAction SilentlyContinue) {
  throw 'Package manifest leaked into publish output.'
}

if (-not $BuildOnly) {
  if (-not $IsWindows) {
    chmod -R a-w "$work/publish"
  }
  $savedRid = $env:HDF5_EXPECTED_RID
  # An unmanifested AnyCPU Framework executable uses the x64 CLR on Windows ARM64.
  $env:HDF5_EXPECTED_RID = if ($isFramework -and $Rid -eq 'win-arm64' -and $NoRuntimeIdentifier -and $FrameworkPlatform -eq 'AnyCPU') {
    'win-x64'
  } else {
    $Rid
  }
  $savedOverride = $env:HDF5_NATIVE_PATH
  $savedBinding = $env:HDF5_EXPECTED_BINDING
  $savedRollForward = $env:DOTNET_ROLL_FORWARD
  $savedRuntimeMajor = $env:HDF5_EXPECTED_RUNTIME_MAJOR
  $env:DOTNET_ROLL_FORWARD = $null
  $env:HDF5_EXPECTED_RUNTIME_MAJOR = $null
  $env:HDF5_NATIVE_PATH = $null
  Push-Location ([IO.Path]::GetTempPath())
  try {
    if ($Aot -or $Bundle) {
      $exe = if ($IsWindows) { "$work/publish/Consumer.exe" } else { "$work/publish/Consumer" }
      & $exe
      & $exe --dont-atexit
      & $exe --recover-loader
      if ($Bundle -ne 'Extract') {
        & $exe --configure-first
      }
      & $exe --missing-direct
      & $exe --registered-close
      $shutdown = & $exe --implicit-close
      if ($shutdown -notcontains 'PASS: HDF5 closed during managed process exit') { throw 'HDF5 close callback did not run at process exit.' }
    } elseif ($isFramework) {
      $frameworkHost = if ($IsLinux) { 'mono' } else { "$work/publish/Consumer.exe" }
      [string[]]$frameworkArgs = if ($IsLinux) { @("$work/publish/Consumer.exe") } else { @() }
      & $frameworkHost @frameworkArgs
      $shutdown = & $frameworkHost @frameworkArgs --implicit-close
      if ($shutdown -notcontains 'PASS: HDF5 closed during managed process exit') { throw 'HDF5 close callback did not run at process exit.' }
      & $frameworkHost @frameworkArgs --appcontext
      & $frameworkHost @frameworkArgs --dont-atexit
      & $frameworkHost @frameworkArgs --recover-loader
      # Without a runtime identifier the libraries are under runtimes/, not beside the executable.
      if (-not $NoRuntimeIdentifier) {
        & $frameworkHost @frameworkArgs --configure-first
      }
      & $frameworkHost @frameworkArgs --missing-direct
    } else {
      $env:HDF5_EXPECTED_BINDING = if ($Legacy) { 'legacy' } else { 'modern' }
      if ($RollForward) {
        # The net8.0 asset must keep working on runtimes newer than the consumer's target.
        $newest = (dotnet --list-runtimes | Where-Object { $_ -match '^Microsoft\.NETCore\.App (\d+)\.' } | ForEach-Object { [int]$Matches[1] } | Measure-Object -Maximum).Maximum
        if ($newest -le 10) {
          throw 'Install a .NET runtime newer than 10 to test roll-forward.'
        }
        $env:DOTNET_ROLL_FORWARD = 'LatestMajor'
        $env:HDF5_EXPECTED_RUNTIME_MAJOR = "$newest"
      }
      $exe = 'dotnet'
      [string[]]$consumerArgs = @("$work/publish/Consumer.dll")
      if ($selfContained -eq 'true') {
        $env:HDF5_EXPECTED_RUNTIME_MAJOR = $Framework.Substring(3).Split('.')[0]
        $exe = if ($IsWindows) { "$work/publish/Consumer.exe" } else { "$work/publish/Consumer" }
        $consumerArgs = @()
      }
      foreach ($mode in @('--auto', '--recover-loader', '--recover-typed', '--registered-close', '--context', '--dont-atexit', '--late-dont-atexit', '--configure-first', '--concurrent-first')) {
        & $exe @consumerArgs $mode
      }
      # A zero exit code alone does not prove that the close callback ran.
      $shutdown = & $exe @consumerArgs --implicit-close
      if ($shutdown -notcontains 'PASS: HDF5 closed during managed process exit') { throw 'HDF5 close callback did not run at process exit.' }
    }
  } finally {
    Pop-Location
    $env:HDF5_EXPECTED_RID = $savedRid
    $env:HDF5_NATIVE_PATH = $savedOverride
    $env:HDF5_EXPECTED_BINDING = $savedBinding
    $env:DOTNET_ROLL_FORWARD = $savedRollForward
    $env:HDF5_EXPECTED_RUNTIME_MAJOR = $savedRuntimeMajor
  }
}

$consumer = if ($Aot -or $Bundle -or $selfContained -eq 'true') {
  if ($Rid.StartsWith('win-')) {
    "$work/publish/Consumer.exe"
  } else {
    "$work/publish/Consumer"
  }
} elseif ($isFramework) { "$work/publish/Consumer.exe" }
else { "$work/publish/Consumer.dll" }
[IO.File]::WriteAllText("$PSScriptRoot/Artifacts/package-consumer/$Rid/latest.txt", $consumer)
Write-Information "Package consumer: $consumer" -InformationAction Continue
