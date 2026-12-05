# Builds a ready-to-run RyzenGuard folder and zip in .\dist
#   powershell -ExecutionPolicy Bypass -File build.ps1
# Needs the .NET SDK (any recent version, the app itself targets .NET Framework 4.8 that ships with Windows 10/11).
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$ryzenAdjVersion = '0.19.0'

# 1. Third-party binaries: RyzenAdj (LGPL-3.0) with its WinRing0 and InpOut drivers, straight from the official release
$deps = Join-Path $root "_deps\ryzenadj-$ryzenAdjVersion"
if (-not (Test-Path "$deps\lib\libryzenadj.dll")) {
    New-Item -ItemType Directory -Force $deps | Out-Null
    $url = "https://github.com/FlyGoat/RyzenAdj/releases/download/v$ryzenAdjVersion/libryzenadj-win64.zip"
    Write-Host "Downloading $url"
    Invoke-WebRequest $url -OutFile "$deps\lib.zip"
    Expand-Archive "$deps\lib.zip" "$deps\lib" -Force
}

# 2. The app
dotnet build (Join-Path $root 'src\RyzenGuard.csproj') -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$version = (Get-Item (Join-Path $root 'src\bin\Release\net48\RyzenGuard.exe')).VersionInfo.ProductVersion -replace '\+.*$', ''

# 3. Folder layout: the drivers must sit next to the exe
$dist = Join-Path $root 'dist'
$out = Join-Path $dist 'RyzenGuard'
Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item (Join-Path $root 'src\bin\Release\net48\RyzenGuard.exe'), (Join-Path $root 'src\bin\Release\net48\RyzenGuard.exe.config') $out
Copy-Item "$deps\lib\libryzenadj.dll", "$deps\lib\WinRing0x64.dll", "$deps\lib\WinRing0x64.sys", "$deps\lib\inpoutx64.dll" $out
Copy-Item (Join-Path $root 'LICENSE'), (Join-Path $root 'THIRD-PARTY-NOTICES.md') $out

$zip = Join-Path $dist "RyzenGuard-$version.zip"
Compress-Archive "$out\*" $zip
Write-Host "Done: $zip"
Get-FileHash $zip -Algorithm SHA256 | ForEach-Object { Write-Host "SHA256 $($_.Hash)" }
