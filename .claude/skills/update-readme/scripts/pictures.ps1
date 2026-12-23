# Records MagGlow in demo mode and rewrites the README's pictures and video in docs. Needs Node.js.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..\..\..").Path
$work = Join-Path $env:TEMP 'MagGlow-pictures'
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force "$work\rec", "$work\theme" | Out-Null

dotnet build "$root\MagGlow" -c Debug -o "$work\app" -v q
if ($LASTEXITCODE -ne 0) { throw 'The app does not build.' }
Copy-Item "$work\app" "$work\themeapp" -Recurse
Copy-Item "$PSScriptRoot\pictures.js" $work
Push-Location $work
try {
    npm install --no-audit --no-fund --silent sharp
    if ($LASTEXITCODE -ne 0) { throw 'Could not install the picture tool (sharp).' }
    node pictures.js theme "$root\README.md" "$work\themeapp\scenes.json"
    if ($LASTEXITCODE -ne 0) { throw 'The example theme in the README does not work.' }

    # The second copy only needs its first pictures, so it is stopped before the video starts.
    $theme = Start-Process "$work\themeapp\MagGlow.exe" -ArgumentList '--record', "`"$work\theme`"" -PassThru
    foreach ($i in 1..40) { if (Test-Path "$work\theme\paint.png") { break }; Start-Sleep 1 }
    Start-Sleep 1; if (-not $theme.HasExited) { $theme.Kill() }

    $rec = Start-Process "$work\app\MagGlow.exe" -ArgumentList '--record', "`"$work\rec`"" -PassThru
    if (-not $rec.WaitForExit(180000)) { $rec.Kill(); throw 'The recording did not finish.' }
    node pictures.js encode "$work\rec" "$work\theme" "$root\docs" "$work\sheet.png"
    if ($LASTEXITCODE -ne 0) { throw 'The pictures could not be made.' }
} finally { Pop-Location }
"Look at this before publishing: $work\sheet.png"
