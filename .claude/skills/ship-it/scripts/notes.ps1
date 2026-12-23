# Writes the GitHub release notes for the current version: its section of CHANGELOG.md plus how to install.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..\..\..").Path
$version = ([xml](Get-Content "$root\MagGlow\MagGlow.csproj" -Raw)).SelectSingleNode('//Version').InnerText
$log = [IO.File]::ReadAllText("$root\CHANGELOG.md").Replace("`r`n", "`n")

$section = [regex]::Match($log, "(?ms)^## \[$([regex]::Escape($version))\] - \d{4}-\d\d-\d\d\n(.*?)(?=^## \[|^\[Unreleased\]:)")
if (-not $section.Success -or -not $section.Groups[1].Value.Trim()) { throw "CHANGELOG.md has no dated section for $version." }
if ($log -match '(?ms)^## \[Unreleased\]\n(.*?)(?=^## \[)' -and $Matches[1].Trim()) { throw "CHANGELOG.md still has lines under Unreleased. Move them to $version." }

$install = @'
## Install

1. Download **MagGlow-VERSION-win-x64.zip** below and extract it.
2. Open `MagGlow.exe` in the extracted folder.
3. The first time, open your strip's settings in the Nanoleaf phone app and tap **Connect to API**.

**Updating?** Exit MagGlow first: right-click its icon next to the clock and choose **Exit**. Before 1.2.0, just close the window. Then replace the old folder. You don't need to pair again. If you've edited `scenes.json`, keep a copy and put it back afterwards.

You need 64-bit Windows 10 or 11. Windows may show "Windows protected your PC", because the app isn't signed with a paid certificate. If you downloaded it from this page, choose **More info > Run anyway**.
'@
$file = "$root\release\notes-$version.md"
New-Item -ItemType Directory -Force "$root\release" | Out-Null
[IO.File]::WriteAllText($file, $section.Groups[1].Value.Trim() + "`n`n" + $install.Replace("`r`n", "`n").Replace('VERSION', $version) + "`n")
$file
