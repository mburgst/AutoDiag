$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& dotnet run --project src/AutoDiag.Desktop
if ($LASTEXITCODE -ne 0) { throw "Desktop failed: $LASTEXITCODE" }
