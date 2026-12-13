param(
    [string]$SourcePath = $(Join-Path (Split-Path -Parent $PSScriptRoot) 'publish\win-x64')
)

$ErrorActionPreference = 'Stop'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\VodkaSessionLauncher'
$desktopShortcut = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Vodka Session Launcher.lnk'
$startMenuDir = Join-Path ([Environment]::GetFolderPath('StartMenu')) 'Programs'
$startMenuShortcut = Join-Path $startMenuDir 'Vodka Session Launcher.lnk'

if (-not (Test-Path -LiteralPath $SourcePath)) {
    throw "Dossier publié introuvable : $SourcePath"
}

New-Item -ItemType Directory -Force $installDir, $startMenuDir | Out-Null
Copy-Item -Path (Join-Path $SourcePath '*') -Destination $installDir -Recurse -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'uninstall.ps1') -Destination $installDir -Force

$executable = Join-Path $installDir 'VodkaSessionLauncher.exe'
if (-not (Test-Path -LiteralPath $executable)) {
    throw "VodkaSessionLauncher.exe est absent du dossier publié."
}

$shell = New-Object -ComObject WScript.Shell
foreach ($shortcutPath in @($desktopShortcut, $startMenuShortcut)) {
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $executable
    $shortcut.WorkingDirectory = $installDir
    $shortcut.Description = 'Vodka Session Launcher'
    $shortcut.Save()
}

Write-Host "Vodka Session Launcher installé dans $installDir"
