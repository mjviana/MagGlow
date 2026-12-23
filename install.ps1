# Builds and installs MagGlow for the current user, with desktop and Start menu shortcuts. Run again to update.
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'MagGlow-App'
$target = Join-Path $env:LOCALAPPDATA 'Programs\MagGlow'
$exe = Join-Path $target 'MagGlow.exe'

dotnet publish (Join-Path $PSScriptRoot 'MagGlow') -c Release -o $source -v q
if ($LASTEXITCODE -ne 0) { throw 'The build failed, so nothing was installed.' }

foreach ($p in Get-Process MagGlow -ErrorAction SilentlyContinue) {
    if ($p.Path -eq $exe -or $p.Path -eq (Join-Path $source 'MagGlow.exe')) {
        # Closing the window only hides MagGlow, so ask it to exit. Versions before 1.2.0 do not know this signal.
        $exit = $null
        if ([Threading.EventWaitHandle]::TryOpenExisting('MagGlow.Exit', [ref]$exit)) { [void]$exit.Set(); $exit.Dispose() } else { [void]$p.CloseMainWindow() }
        if (-not $p.WaitForExit(5000)) { $p.Kill(); $p.WaitForExit() }
    }
}
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $source '*') $target -Recurse -Force

$shell = New-Object -ComObject WScript.Shell
foreach ($folder in [Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop')) {
    $link = $shell.CreateShortcut((Join-Path $folder 'MagGlow.lnk'))
    $link.TargetPath = $exe
    $link.WorkingDirectory = $target
    $link.IconLocation = "$exe,0"
    $link.Description = 'Control your Secretlab MAGRGB lights'
    $link.Save()
    "Shortcut: $($link.FullName)"
}
"Installed: $exe ($(Test-Path $exe))"
$menu = Join-Path ([Environment]::GetFolderPath('Programs')) 'MagGlow.lnk'
Start-Process $menu
'Done. MagGlow is open.'
