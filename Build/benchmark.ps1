#requires -Version 7.4
<#
.SYNOPSIS
Benchmarks the published Windows x64 HDF.PInvoke packages in isolated processes.
.PARAMETER CurrentPackage
Path to the validated HDF.PInvoke package for this checkout.
.PARAMETER BaselinePackage
Optional offline copy of the published HDF.PInvoke.1.10.11.nupkg.
.PARAMETER PreviousPackage
Compare a previous 2.3 wrapper with the current package and 1.10.11 on focused text and error-stack workloads.
.PARAMETER InvestigationOnly
Run only the two Framework workers and the focused metadata and 128-string workloads.
.PARAMETER Rounds
Fresh worker processes per variant. Variant order rotates across rounds.
.PARAMETER Samples
Timed batches per workload in each process.
.PARAMETER Milliseconds
Target minimum duration for a calibrated batch.
#>
param(
  [Parameter(Mandatory)][string]$CurrentPackage,
  [string]$BaselinePackage,
  [string]$PreviousPackage,
  [switch]$InvestigationOnly,
  [ValidateRange(1, 25)][int]$Rounds = 3,
  [ValidateRange(1, 25)][int]$Samples = 5,
  [ValidateRange(5, 2000)][int]$Milliseconds = 40
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if (!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture -ne 'X64') {
  throw 'The published 1.10.11 native baseline requires a Windows x64 benchmark host.'
}

$root = Split-Path $PSScriptRoot -Parent
if ($PreviousPackage) {
  if ($InvestigationOnly) { throw 'Choose one benchmark focus.' }
  $PreviousPackage = (Resolve-Path -LiteralPath $PreviousPackage).Path
}
$current = (Resolve-Path $CurrentPackage).Path
$version = dotnet msbuild "$root/Sources/HDF.PInvoke/HDF.PInvoke.csproj" -nologo -getProperty:PackageVersion | Select-Object -Last 1
$work = Join-Path ([IO.Path]::GetTempPath()) ('hdfbench-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$out = Join-Path $PSScriptRoot ('Artifacts/benchmarks/' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory $work, $out
Write-Host "Results: $out"

function Get-Median([double[]]$Values) {
  $sorted = @($Values | Sort-Object)
  $middle = $sorted.Count -shr 1
  if ($sorted.Count % 2) { return $sorted[$middle] }
  return ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

$allVariants = @(
  @{ Name = 'old-framework'; Asset = 'old'; Framework = 'net472'; Lib = 'lib' }
  @{ Name = 'legacy-framework'; Asset = 'legacy'; Framework = 'net472'; Lib = 'lib/netstandard2.0' }
  @{ Name = 'legacy-net8'; Asset = 'legacy'; Framework = 'net8.0'; Lib = 'lib/netstandard2.0' }
  @{ Name = 'modern-net8'; Asset = 'modern'; Framework = 'net8.0'; Lib = 'lib/net8.0' }
  @{ Name = 'modern-net11'; Asset = 'modern'; Framework = 'net11.0'; Lib = 'lib/net8.0' }
  @{ Name = 'aot-net11'; Asset = 'modern'; Framework = 'net11.0'; Lib = 'lib/net8.0' }
)

if ($PreviousPackage) {
  $allVariants = @(
    $allVariants[0]
    foreach ($v in $allVariants[1..3]) {
      $prior = $v.Clone()
      $prior.Name = 'previous-' + $v.Name
      $prior.Previous = $true
      $prior
      $v
    }
  )
}

$variants = if ($InvestigationOnly) { $allVariants | Where-Object { $_.Framework -eq 'net472' } } else { $allVariants }
$savedInvestigation = $env:HDF_BENCH_INVESTIGATION
if ($BaselinePackage) { $BaselinePackage = (Resolve-Path $BaselinePackage).Path }
$savedNativePath = $env:HDF5_NATIVE_PATH
$savedAot = $env:HDF_BENCH_AOT
$savedCulture = [cultureinfo]::CurrentCulture
Push-Location $work
try {
  # Always measure the libraries extracted from the selected packages.
  $env:HDF5_NATIVE_PATH = $null
  $env:HDF_BENCH_INVESTIGATION = if ($PreviousPackage) { 'strings' } elseif ($InvestigationOnly) { '1' } else { '0' }
  # Keep numeric CSV fields portable across benchmark hosts and analysis tools.
  [cultureinfo]::CurrentCulture = [cultureinfo]::InvariantCulture
  if ($BaselinePackage) {
    $old = $BaselinePackage
  } else {
    $old = Join-Path $work 'baseline.nupkg'
    Invoke-WebRequest 'https://api.nuget.org/v3-flatcontainer/hdf.pinvoke/1.10.11/hdf.pinvoke.1.10.11.nupkg' -OutFile $old
  }
  $oldHash = (Get-FileHash $old).Hash
  if ($oldHash -ne 'BF0B12B212A3D8EAFB289CFA2DDD6311243D165B151F5A3259292774F21F4D43') {
    throw 'Baseline differs from the published HDF.PInvoke 1.10.11 package.'
  }
  [IO.Compression.ZipFile]::ExtractToDirectory($old, "$work/old")
  [IO.Compression.ZipFile]::ExtractToDirectory($current, "$work/current")
  [xml]$spec = Get-Content "$work/current/HDF.PInvoke.nuspec" -Raw
  if ($spec.package.metadata.id -ne 'HDF.PInvoke' -or $spec.package.metadata.version -cne $version) { throw "Expected HDF.PInvoke $version." }

  if ($PreviousPackage) {
    [IO.Compression.ZipFile]::ExtractToDirectory($PreviousPackage, "$work/previous")
    [xml]$priorSpec = Get-Content "$work/previous/HDF.PInvoke.nuspec" -Raw
    if ($priorSpec.package.metadata.id -ne 'HDF.PInvoke' -or $priorSpec.package.metadata.version -notlike '2.3.*') {
      throw 'Expected a previous HDF.PInvoke 2.3 package.'
    }
  }

  # The repository builds with SDK 10. Only the standalone benchmark matrix requires SDK 11.
  '{"sdk":{"version":"11.0.100","rollForward":"latestFeature","allowPrerelease":false}}' | Set-Content global.json
  $metadata = [ordered]@{
    OS = [Runtime.InteropServices.RuntimeInformation]::OSDescription
    CPU = (Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty Name)
    SDK = (dotnet --version); Rounds = $Rounds; Samples = $Samples; BatchMilliseconds = $Milliseconds
    Utc = [datetime]::UtcNow.ToString('o'); BaselineSHA256 = $oldHash; CurrentSHA256 = (Get-FileHash $current).Hash
  }
  if ($PreviousPackage) {
    $metadata.PreviousSHA256 = (Get-FileHash $PreviousPackage).Hash
    $metadata.PreviousVersion = $priorSpec.package.metadata.version
  }
  $metadata | ConvertTo-Json | Set-Content "$out/environment.json"

  foreach ($v in $variants) {
    $dir = Join-Path $work $v.Name
    $null = New-Item -ItemType Directory $dir
    Copy-Item "$root/Tests/Benchmarks/*.cs", "$root/Tests/Benchmarks/*.csproj" $dir
    $pkg = if ($v.Asset -eq 'old') { "$work/old" } elseif ($v.Previous) { "$work/previous" } else { "$work/current" }
    $aot = $v.Name -eq 'aot-net11'
    $properties = @("-p:BenchAsset=$($v.Asset)", "-p:BenchFramework=$($v.Framework)",
      "-p:BenchAssembly=$pkg/$($v.Lib)/HDF.PInvoke.dll", '-p:AllowUnsafeBlocks=true', '-p:LangVersion=14.0',
      '-p:PlatformTarget=x64', '-p:Prefer32Bit=false')
    if ($aot) { $properties += @('-r', 'win-x64', '-p:PublishAot=true') }
    dotnet publish "$dir/HDF.PInvoke.Benchmarks.csproj" -c Release -o "$dir/pub" @properties
    $native = if ($v.Asset -eq 'old') { "$pkg/build/bin64" } else { "$pkg/runtimes/win-x64/native" }
    $destination = if ($v.Asset -eq 'old') { "$dir/pub/bin64" } else { "$dir/pub" }
    $null = New-Item -ItemType Directory -Force $destination
    Copy-Item "$native/*.dll" $destination
  }

  $rows = foreach ($round in 1..$Rounds) {
    for ($i = 0; $i -lt $variants.Count; $i++) {
      $v = $variants[($i + $round - 1) % $variants.Count]
      $name = $v.Name
      $env:HDF_BENCH_AOT = if ($name -eq 'aot-net11') { '1' } else { '0' }
      $csv = "$out/$name-$round.csv"
      & "$work/$name/pub/HDF.PInvoke.Benchmarks.exe" $csv $Samples $Milliseconds | Tee-Object -FilePath "$out/$name-$round.log" | Out-Host
      foreach ($group in (Import-Csv $csv | Group-Object Workload)) {
        $times = foreach ($line in $group.Group) { [double]::Parse($line.NsPerOp, [cultureinfo]::InvariantCulture) }
        $allocation = @($group.Group | Where-Object ManagedBytesPerOp -ne '' | ForEach-Object { [double]::Parse($_.ManagedBytesPerOp, [cultureinfo]::InvariantCulture) })
        [pscustomobject]@{ ManagedBytesPerOp = if ($allocation.Count) { Get-Median $allocation }; Variant = $name; Workload = $group.Name; Round = $round; NsPerOp = Get-Median $times }
      }
    }
  }

  $rows | Export-Csv "$out/rounds.csv"
  $summary = foreach ($group in ($rows | Group-Object Variant, Workload)) {
    $first = $group.Group[0]
    [pscustomobject]@{ Variant = $first.Variant; Workload = $first.Workload; MedianNs = Get-Median $group.Group.NsPerOp
      MinRoundNs = ($group.Group.NsPerOp | Measure-Object -Minimum).Minimum; MaxRoundNs = ($group.Group.NsPerOp | Measure-Object -Maximum).Maximum
      ManagedBytesPerOp = if ($null -ne $first.ManagedBytesPerOp) { Get-Median $group.Group.ManagedBytesPerOp }; RatioToOld = $null }
  }
  $oldTimes = @{}
  foreach ($row in $summary | Where-Object Variant -eq 'old-framework') { $oldTimes[$row.Workload] = $row.MedianNs }
  foreach ($row in $summary) {
    if ($oldTimes.ContainsKey($row.Workload)) { $row.RatioToOld = $row.MedianNs / $oldTimes[$row.Workload] }
  }
  $summary | Sort-Object Workload, Variant | Export-Csv "$out/summary.csv"
  $pairs = if ($PreviousPackage) {
    'legacy-framework/previous-legacy-framework', 'legacy-net8/previous-legacy-net8', 'modern-net8/previous-modern-net8'
  } else {
    'legacy-framework/old-framework', 'modern-net8/legacy-net8', 'aot-net11/modern-net11'
  }

  # Present matched runtime comparisons alongside the absolute measurements.
  $report = foreach ($group in ($summary | Group-Object Workload | Sort-Object Name)) {
    $time = @{}
    foreach ($row in $group.Group) { $time[$row.Variant] = $row.MedianNs }
    $cells = foreach ($v in $allVariants) {
      if ($time.ContainsKey($v.Name)) { ($time[$v.Name] / 1000).ToString('0.000', [cultureinfo]::InvariantCulture) } else { '—' }
    }
    $ratios = foreach ($pair in $pairs) {
      $a, $b = $pair.Split('/')
      if ($time.ContainsKey($a) -and $time.ContainsKey($b)) { ($time[$a] / $time[$b]).ToString('0.00', [cultureinfo]::InvariantCulture) } else { '—' }
    }
    "| $($group.Name) | $($cells -join ' | ') | $($ratios -join ' | ') |"
  }
  @(
    '# HDF.PInvoke benchmark results'
    ''
    "Host: $($metadata.CPU), $($metadata.OS), SDK $($metadata.SDK). Process rounds: $Rounds. Batches per workload: $Samples."
    ''
    'Medians are in microseconds per operation. Ratios below one indicate lower elapsed time for the numerator. Each comparison uses matching workloads.'
    ''
    if ($PreviousPackage) {
      "Previous package: $($metadata.PreviousVersion). Ratios compare current with previous on the same runtime. Manual transfers use the pointer API."
      ''
      '| Workload | 1.10 Framework | Previous Framework | Current Framework | Previous legacy .NET 8 | Current legacy .NET 8 | Previous modern .NET 8 | Current modern .NET 8 | Framework ratio | Legacy ratio | Modern ratio |'
      '|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|'
    } else {
      '| Workload | 1.10 Framework | 2.3 Framework | Legacy .NET 8 | Modern .NET 8 | .NET 11 JIT | .NET 11 AOT | Framework new/old | .NET 8 modern/legacy | .NET 11 AOT/JIT |'
      '|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|'
    }
    $report
  ) | Set-Content "$out/report.md"
  Write-Host "Completed: $out/report.md"
} finally {
  [cultureinfo]::CurrentCulture = $savedCulture
  $env:HDF_BENCH_INVESTIGATION = $savedInvestigation
  $env:HDF5_NATIVE_PATH = $savedNativePath
  $env:HDF_BENCH_AOT = $savedAot
  Pop-Location
  # Only remove the unique scratch directory created above; retain samples and runtime logs.
  $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
  $resolved = (Resolve-Path -LiteralPath $work).Path
  if ([IO.Path]::GetDirectoryName($resolved) -eq $tempRoot.TrimEnd('\') -and [IO.Path]::GetFileName($resolved) -match '^hdfbench-[0-9a-f]{8}$') {
    Remove-Item -Recurse -Force -LiteralPath $resolved
  }
}
