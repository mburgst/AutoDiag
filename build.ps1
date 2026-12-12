$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed: $LASTEXITCODE" } }
Run-Dotnet restore AutoDiag.slnx
Run-Dotnet build AutoDiag.slnx -c Debug --no-restore
Run-Dotnet run --project tests/AutoDiag.Checks --no-build
