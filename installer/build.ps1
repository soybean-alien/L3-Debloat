# L3 Debloat by soybean_alien
# GPL-3.0 License
#
# Publishes the app and builds the installer into artifacts\installer. Needs the .NET 8 SDK and Inno Setup 6.
# -Private keeps Lian Li's artwork and writes to artifacts\private: only for your own PC.
param([switch]$Private)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$publish = Join-Path $root 'artifacts\publish'
$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 was not found.' }
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
$project = Join-Path $root 'src\L3Debloat\L3Debloat.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o $publish
if ($LASTEXITCODE) { throw 'The app did not build.' }
$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version
$options = @("/DAppVersion=$version", '/Qp'); if ($Private) { $options += '/DPrivate' }
& $iscc @options (Join-Path $PSScriptRoot 'L3Debloat.iss')
if ($LASTEXITCODE) { throw 'The installer did not build.' }
