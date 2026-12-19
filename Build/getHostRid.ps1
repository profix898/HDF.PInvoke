#requires -Version 7.4

<#
.SYNOPSIS
Returns the supported runtime identifier for the current PowerShell process.
.DESCRIPTION
Managed tests must match the process architecture, including under emulation.
Native builds additionally require the OS architecture to match.
#>
$ErrorActionPreference = 'Stop'
$arch = [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString().ToLowerInvariant()
$os = if ($IsWindows) { 'win' }
elseif ($IsMacOS) { 'osx' }
elseif ($IsLinux) {
  if ([Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier.StartsWith('linux-musl-')) { 'linux-musl' }
  else { 'linux' }
} else { throw 'Unsupported operating system.' }

if ($arch -notin 'x64', 'arm64' -or ($IsMacOS -and $arch -ne 'arm64')) {
  throw "Unsupported runtime: $os-$arch."
}
"$os-$arch"
