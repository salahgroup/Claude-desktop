param([switch]$Icon)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }

if ($Icon) {
    $pkg = (Get-AppxPackage -Name Claude | Sort-Object Version -Descending | Select-Object -First 1).InstallLocation
    if (-not $pkg) { throw "Application Claude introuvable." }
    Add-Type -Path tools\RedIcon.cs -ReferencedAssemblies System.Drawing
    [RedIcon]::BuildIco("$pkg\assets", "$PSScriptRoot\assets\claude2.ico", "$PSScriptRoot\assets\logo.png")
    Write-Host "Logo rouge regenere." -ForegroundColor Green
}

New-Item -ItemType Directory -Force dist | Out-Null
$common = @('/nologo', '/codepage:65001', '/target:winexe', '/optimize+', '/win32manifest:src\app.manifest',
            '/win32icon:assets\claude2.ico', '/resource:assets\claude2.ico,claude2.ico', '/resource:assets\logo.png,logo.png',
            '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Management.dll')

& $csc @common /out:dist\Claude2.exe src\Common.cs src\Icons.cs src\Ui.cs src\Manager.cs src\Launcher.cs
if ($LASTEXITCODE -ne 0) { throw "Echec de compilation du lanceur." }

& $csc @common /out:dist\Claude2-Setup.exe /resource:dist\Claude2.exe,Claude2.exe src\Common.cs src\Icons.cs src\Ui.cs src\Installer.cs
if ($LASTEXITCODE -ne 0) { throw "Echec de compilation de l'installateur." }

Write-Host "OK : dist\Claude2-Setup.exe" -ForegroundColor Green
