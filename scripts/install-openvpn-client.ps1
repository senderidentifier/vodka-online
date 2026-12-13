$ErrorActionPreference = 'Stop'

$isAdmin = ([Security.Principal.WindowsPrincipal] `
    [Security.Principal.WindowsIdentity]::GetCurrent()
).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    $scriptPath = $MyInvocation.MyCommand.Path
    Start-Process -FilePath 'powershell.exe' `
        -ArgumentList @(
            '-NoProfile',
            '-ExecutionPolicy',
            'Bypass',
            '-File',
            "`"$scriptPath`""
        ) `
        -Verb RunAs `
        -Wait
    exit $LASTEXITCODE
}

winget install `
    --id OpenVPNTechnologies.OpenVPN `
    --exact `
    --accept-source-agreements `
    --accept-package-agreements
