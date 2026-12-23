# Lints the code and tests the connection code and the interface at the same time, with a simulated strip.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..\..\..").Path
$work = Join-Path $env:TEMP 'MagGlow-check'
$shots = Join-Path $work 'shots'
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force $shots | Out-Null

# --no-incremental: without it, code that is already built would skip the lint rules
dotnet build "$root\MagGlow" -c Debug -o "$work\app" -v q --no-incremental -warnaserror
if ($LASTEXITCODE -ne 0) { throw 'The app does not build, or breaks a lint rule (see above).' }
dotnet build "$root\MagGlow.Tests" -v q --no-incremental -warnaserror
if ($LASTEXITCODE -ne 0) { throw 'The tests do not build, or break a lint rule (see above).' }
$lint = foreach ($kind in 'whitespace', 'style') {
    $l = Start-Process dotnet -ArgumentList 'format', $kind, "`"$root\MagGlow.slnx`"", '--verify-no-changes', '--no-restore' -PassThru -NoNewWindow -RedirectStandardError "$work\$kind.txt" -RedirectStandardOutput "$work\$kind-out.txt"
    $null = $l.Handle
    [pscustomobject]@{ Kind = $kind; Process = $l }
}
$app = Start-Process "$work\app\MagGlow.exe" -ArgumentList '--shots', "`"$shots`"" -PassThru
$null = $app.Handle
dotnet run --no-build --project "$root\MagGlow.Tests"
$tests = $LASTEXITCODE
if (-not $app.WaitForExit(90000)) { $app.Kill(); throw 'The interface checks did not finish.' }
if (-not (Test-Path "$shots\log.txt")) { throw "The app stopped early (exit code $($app.ExitCode))." }

$log = Get-Content "$shots\log.txt" -Encoding UTF8
$log
"Screenshots: $shots"
$failed = @($log -like 'FAIL*').Count + $tests
foreach ($l in $lint) {
    if (-not $l.Process.WaitForExit(60000)) { $l.Process.Kill(); "FAIL lint: $($l.Kind) did not finish"; $failed++ }
    elseif ($l.Process.ExitCode) { Get-Content "$work\$($l.Kind).txt"; "FAIL lint: $($l.Kind)"; $failed++ }
    else { "ok   lint: $($l.Kind)" }
}
if ($failed) { "$failed FAILED"; exit 1 }
'EVERYTHING PASSED'
