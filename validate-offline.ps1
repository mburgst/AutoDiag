# No adapter/driver operations. Run before the first hardware test.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install the .NET 10 SDK first.' }
$base = [Environment]::GetFolderPath('LocalApplicationData')
if ([string]::IsNullOrWhiteSpace($base)) { throw 'Local application data directory unavailable.' }
$logDir = Join-Path (Join-Path $base 'AutoDiag/offline-validation') ([DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $logDir | Out-Null
function Invoke-OfflineCheck([string]$Name,[string[]]$Arguments) {
    & dotnet @Arguments > (Join-Path $logDir "$Name.stdout.txt") 2> (Join-Path $logDir "$Name.stderr.txt")
    if ($LASTEXITCODE -ne 0) { throw "$Name failed (exit $LASTEXITCODE). Private logs: $logDir" }
    Write-Host "$Name OK"
}
Invoke-OfflineCheck 'sdk' @('--info')
Invoke-OfflineCheck 'restore' @('restore','AutoDiag.slnx')
Invoke-OfflineCheck 'build' @('build','AutoDiag.slnx','-c','Release','--no-restore')
Invoke-OfflineCheck 'checks' @('run','--project','tests/AutoDiag.Checks','-c','Release','--no-build')
$cli = @('run','--project','src/AutoDiag.Cli','-c','Release','--no-build','--')
Invoke-OfflineCheck 'adapter-lab' ($cli + @('adapter-lab','suite'))
Invoke-OfflineCheck 'lifecycle-lab' ($cli + @('lifecycle-lab','suite'))
Invoke-OfflineCheck 'uds-lab' ($cli + @('lab','suite'))
Invoke-OfflineCheck 'reference-comparison' ($cli + @('reference-compare','examples/reference-baseline-demo.json','examples/reference-candidate-demo.json'))
Invoke-OfflineCheck 'reference-plan' ($cli + @('reference-plan','examples/reference-baseline-demo.json','cruise'))
Invoke-OfflineCheck 'standard-obd-review' ($cli + @('standard-obd-review','4101810FC848','43010571','47010571','4A00'))
Invoke-OfflineCheck 'acquisition-plan' ($cli + @('acquisition-plan','examples/dossier-demo.json'))
Invoke-OfflineCheck 'definition-profiles' ($cli + @('definition-profiles','examples/definitions-demo.json'))
Invoke-OfflineCheck 'recorder-plan' ($cli + @('recorder-plan','battery'))
Invoke-OfflineCheck 'trigger-review' ($cli + @('trigger-review','examples/trigger-voltage-demo.json','voltage','below','12.5','0.2','2','2','2'))
Invoke-OfflineCheck 'electrical-plan' ($cli + @('electrical-plan','examples/dossier-demo.json'))
Invoke-OfflineCheck 'session-review' ($cli + @('session-review','examples/dossier-demo.json'))
Invoke-OfflineCheck 'module-history' ($cli + @('module-history','examples/reference-baseline-demo.json','examples/reference-history-demo.json'))
$fixtureDb = Join-Path $logDir 'reference-fixture.db'
$referenceCli = $cli + @('history','--db',$fixtureDb)
$earlyReference = 'examples/reference-baseline-demo.json'
$lateReference = 'examples/reference-history-demo.json'
$fixtureContext = 'Synthetic stationary fixture'
Invoke-OfflineCheck 'history-fixture-profile' ($referenceCli + @('add-vehicle','Offline test fixture','Q5 example','unknown','2010','unknown'))
$profile = Get-Content -Raw -LiteralPath (Join-Path $logDir 'history-fixture-profile.stdout.txt') | ConvertFrom-Json
Invoke-OfflineCheck 'history-import-reference-before' ($referenceCli + @('import-reference',$profile.id,$earlyReference,$fixtureContext,'Before fixture'))
Invoke-OfflineCheck 'history-import-reference-after' ($referenceCli + @('import-reference',$profile.id,$lateReference,$fixtureContext,'After fixture'))
$referenceBefore = Get-Content -Raw -LiteralPath (Join-Path $logDir 'history-import-reference-before.stdout.txt') | ConvertFrom-Json
$referenceAfter = Get-Content -Raw -LiteralPath (Join-Path $logDir 'history-import-reference-after.stdout.txt') | ConvertFrom-Json
Invoke-OfflineCheck 'history-module-review' ($referenceCli + @('module-history',$referenceBefore.id,$referenceAfter.id))
$historyReview = Get-Content -Raw -LiteralPath (Join-Path $logDir 'history-module-review.stdout.txt') | ConvertFrom-Json
$engineChanges = @($historyReview.modules | Where-Object address -eq '01' | ForEach-Object changes)
if ($historyReview.vehicleProfileId -ne $profile.id -or $historyReview.source -ne 'simulation' -or
    $historyReview.captureContext -ne $fixtureContext -or $historyReview.captureCount -ne 2 -or
    $engineChanges.Count -ne 1 -or $engineChanges[0].field -ne 'softwareVersion' -or $engineChanges[0].newValue -ne '0002') {
    throw "Stored module history differs from the synthetic fixture. Private logs: $logDir"
}
Invoke-OfflineCheck 'history-reference-plan' ($referenceCli + @('reference-plan',$referenceAfter.id,'cruise'))
$plan = Get-Content -Raw -LiteralPath (Join-Path $logDir 'history-reference-plan.stdout.txt') | ConvertFrom-Json
if ($plan.vehicleProfileId -ne $profile.id -or $plan.plan.source -ne 'simulation' -or $plan.plan.items[0].address -ne '19') {
    throw "Stored reference plan differs from the synthetic fixture. Private logs: $logDir"
}
Write-Host "Offline checks completed. Private logs: $logDir"
Write-Host 'No adapter was opened. GUI smoke test and GD101 validation still required. Review logs before sharing.'
