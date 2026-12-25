[CmdletBinding()]
param([switch]$Test, [switch]$Package, [switch]$Installer)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $fx 'csc.exe'
    if (!(Test-Path $compiler)) { throw 'Install .NET Framework 4.8 with the 64-bit C# compiler.' }

    $refs = 'WindowsBase','PresentationCore','PresentationFramework' |
        ForEach-Object { "/reference:$fx\WPF\$_.dll" }
    $refs += '/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll'
    $sounds = 0..8 | ForEach-Object { "/resource:assets\audio\tone$_.pcm,tone$_.pcm" }
    $sources = Get-ChildItem -Path src,tests -File -Recurse -Filter '*.cs' |
        Sort-Object FullName | ForEach-Object { $_.FullName }

    & $compiler /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:assets\icon\BounceMeter.ico /out:BounceMeter.exe /reference:System.Xaml.dll @refs @sounds @sources
    if ($LASTEXITCODE) { throw "Compiler failed ($LASTEXITCODE)" }

    $exe = Get-Item -LiteralPath '.\BounceMeter.exe'
    Write-Output "Built $($exe.Name) $($exe.VersionInfo.ProductVersion)"
    if ($Test -or $Package -or $Installer) {
        $output = New-Item -ItemType Directory -Path 'artifacts\test' -Force
        $process = Start-Process -FilePath $exe.FullName -WorkingDirectory $output.FullName -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
        Get-Content -LiteralPath (Join-Path $output.FullName 'test.log')
        if ($process.ExitCode) { throw "Self-test failed ($($process.ExitCode))" }
    }

    if ($Package) {
        $zip = 'BounceMeter-Win11.zip'
        Compress-Archive -LiteralPath $exe.FullName, (Resolve-Path README.md).Path, (Resolve-Path docs).Path -DestinationPath $zip -Force
        Get-FileHash -Algorithm SHA256 -LiteralPath $zip
    }
    if ($Installer) {
        & (Join-Path $PSScriptRoot 'scripts\build-installer.ps1')
    }
} finally {
    Pop-Location
}
