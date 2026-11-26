param([string]$StateDirectory = (Join-Path $PSScriptRoot 'bin/demo-state'))

$ErrorActionPreference = 'Stop'
$statePath = Join-Path ([IO.Path]::GetFullPath($StateDirectory)) 'processes.json'
if (!(Test-Path -LiteralPath $statePath)) { throw 'No demo process metadata found.' }
$demoState = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
$apiProcess = Get-CimInstance Win32_Process -Filter "ProcessId = $($demoState.ApiPid)" -ErrorAction SilentlyContinue
if ($null -ne $apiProcess) {
    if ($apiProcess.Name -ne 'dotnet.exe' -or $apiProcess.CommandLine -notlike '*MinXEnterpriseCommunications.dll*') {
        throw 'The stored process ID belongs to another application; it was not stopped.'
    }
    Stop-Process -Id $demoState.ApiPid
}
& (Join-Path $demoState.PostgresBin 'pg_ctl.exe') -D (Join-Path $demoState.StateDirectory 'postgres-data') -m fast -w stop
if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL did not stop successfully.' }
Write-Output 'Local demo stopped. Database files were retained.'
