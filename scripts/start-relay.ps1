$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
if (-not $env:PORT) {
    $env:PORT = '8787'
}
dotnet run --project VodkaSessionRelay\VodkaSessionRelay.csproj -c Release
