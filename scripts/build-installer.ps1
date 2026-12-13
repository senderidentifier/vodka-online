$ErrorActionPreference = 'Stop'
$scripts = $PSScriptRoot
& (Join-Path $scripts 'publish.ps1')
& (Join-Path $scripts 'install.ps1') `
    -SourcePath (Join-Path (Split-Path -Parent $scripts) 'publish\win-x64')
