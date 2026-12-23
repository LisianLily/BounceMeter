[CmdletBinding()]
param(
    [string]$Compiler = $env:ISCC_PATH
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Get-Item -LiteralPath (Join-Path $root 'BounceMeter.exe')
if (!$Compiler) {
    $command = Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue
    if ($command) { $Compiler = $command.Source }
}
if (!$Compiler) {
    throw 'Install Inno Setup 6.7.3, then add ISCC.exe to PATH or set ISCC_PATH to its full path.'
}

$definition = Join-Path $root 'installer\BounceMeter.iss'
& $Compiler /Q $definition
if ($LASTEXITCODE) { throw "Inno Setup failed ($LASTEXITCODE)" }

$setup = Get-Item -LiteralPath (Join-Path $root 'BounceMeter-Setup.exe')
if ($setup.VersionInfo.ProductVersion.Trim() -ne $exe.VersionInfo.ProductVersion.Trim()) {
    throw 'The setup version does not match the application.'
}
Get-FileHash -Algorithm SHA256 -LiteralPath $setup.FullName
