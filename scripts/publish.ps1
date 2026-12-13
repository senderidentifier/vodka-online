$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)

dotnet restore VodkaSessionLauncher.sln
dotnet publish VodkaSessionLauncher\VodkaSessionLauncher.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -o publish\win-x64

if ($LASTEXITCODE -ne 0) {
    throw "La publication native a échoué (code $LASTEXITCODE)."
}
