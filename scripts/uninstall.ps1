$ErrorActionPreference = 'Stop'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\VodkaSessionLauncher'
$desktopShortcut = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Vodka Session Launcher.lnk'
$startMenuShortcut = Join-Path ([Environment]::GetFolderPath('StartMenu')) 'Programs\Vodka Session Launcher.lnk'

Get-Process -Name 'VodkaSessionLauncher' -ErrorAction SilentlyContinue |
    Stop-Process -Force

Remove-Item -LiteralPath $desktopShortcut, $startMenuShortcut -Force -ErrorAction SilentlyContinue
if (Test-Path -LiteralPath $installDir) {
    Remove-Item -LiteralPath $installDir -Recurse -Force
}

Write-Host 'Vodka Session Launcher désinstallé.'
