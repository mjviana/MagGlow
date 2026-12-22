# Makes release\MagGlow-<version>-win-x64.zip: a copy of MagGlow that runs without installing .NET.
# WPF does not start from a single-file build, so the download is a folder.
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'MagGlow\MagGlow.csproj'
$release = Join-Path $PSScriptRoot 'release'
$folder = Join-Path $release 'MagGlow'
$version = ([xml](Get-Content $project -Raw)).SelectSingleNode('//Version').InnerText
$zip = Join-Path $release "MagGlow-$version-win-x64.zip"

if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained -o $folder -v q -p:DebugType=none -p:SatelliteResourceLanguages=en
if ($LASTEXITCODE -ne 0) { throw 'The build failed, so no download was made.' }
Copy-Item (Join-Path $PSScriptRoot 'LICENSE') (Join-Path $folder 'LICENSE.txt')

Compress-Archive $folder $zip -Force
"Ready: $zip ({0:N0} MB)" -f ((Get-Item $zip).Length / 1MB)
