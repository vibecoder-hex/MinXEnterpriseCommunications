param(
    [Parameter(Mandatory = $true)][string]$PostgresBin,
    [string]$DotnetPath = 'dotnet',
    [string]$StateDirectory = (Join-Path $PSScriptRoot 'bin/demo-state')
)

$ErrorActionPreference = 'Stop'
$dotnetCommand = (Get-Command $DotnetPath -ErrorAction Stop).Source
$sdkVersion = & $dotnetCommand --version
if ($LASTEXITCODE -ne 0 -or [int]($sdkVersion.Split('.')[0]) -lt 11) {
    throw 'The demo requires .NET SDK 11 or later.'
}
$pgBin = (Resolve-Path -LiteralPath $PostgresBin).Path
$stateRoot = [IO.Path]::GetFullPath($StateDirectory)
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$dataPath = Join-Path $stateRoot 'postgres-data'
$credentialsPath = Join-Path $stateRoot 'local-credentials.json'
if (Get-NetTCPConnection -State Listen -LocalPort 5212 -ErrorAction SilentlyContinue) {
    throw 'Port 5212 is occupied. Stop the existing API before starting this demo.'
}
New-Item -ItemType Directory -Path $stateRoot -Force > $null

if (!(Test-Path -LiteralPath $credentialsPath)) {
    if (Test-Path -LiteralPath (Join-Path $dataPath 'PG_VERSION')) {
        throw 'Existing database found without matching demo credentials; use a new state directory.'
    }
    $credentials = [PSCustomObject]@{
        DbPassword = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
        JwtKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
        DemoPassword = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    }
    $credentials | ConvertTo-Json | Set-Content -LiteralPath $credentialsPath -Encoding utf8
}
$credentials = Get-Content -LiteralPath $credentialsPath -Raw | ConvertFrom-Json

if (!(Test-Path -LiteralPath (Join-Path $dataPath 'PG_VERSION'))) {
    $passwordFile = Join-Path $stateRoot 'initdb-password.tmp'
    [IO.File]::WriteAllText($passwordFile, $credentials.DbPassword, [Text.UTF8Encoding]::new($false))
    try {
        & (Join-Path $pgBin 'initdb.exe') -D $dataPath --username=minx_demo --pwfile=$passwordFile --encoding=UTF8 --locale=C --auth-host=scram-sha-256 --auth-local=scram-sha-256
        if ($LASTEXITCODE -ne 0) { throw 'initdb failed.' }
    }
    finally {
        Remove-Item -LiteralPath $passwordFile -Force
    }
}

$pgCtl = Join-Path $pgBin 'pg_ctl.exe'
& $pgCtl -D $dataPath status > $null 2>&1
if ($LASTEXITCODE -ne 0) {
    if (Get-NetTCPConnection -State Listen -LocalPort 55432 -ErrorAction SilentlyContinue) {
        throw 'Port 55432 is already occupied by a different database instance.'
    }
    $postgresLog = Join-Path $stateRoot 'postgres.log'
    $postgresStart = Start-Process -FilePath $pgCtl -ArgumentList @(
        '-D', ('"' + $dataPath + '"'), '-l', ('"' + $postgresLog + '"'),
        '-o', '"-h 127.0.0.1 -p 55432"', '-w', 'start'
    ) -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $stateRoot 'postgres-start.stdout.log') `
        -RedirectStandardError (Join-Path $stateRoot 'postgres-start.stderr.log')
    # Start-Process -Wait also waits for the long-lived PostgreSQL descendant.
    # Wait only for pg_ctl, which exits after the server becomes ready.
    $postgresStart.WaitForExit()
    if ($postgresStart.ExitCode -ne 0) { throw 'PostgreSQL startup failed; see postgres-start logs in the state directory.' }
}

$environmentValues = @{
    DOTNET_ROOT = Split-Path -Parent $dotnetCommand
    MINX_DEMO_CONNECTION = "Host=127.0.0.1;Port=55432;Database=minx_demo_qa;Username=minx_demo;Password=$($credentials.DbPassword)"
    MINX_DEMO_PASSWORD = $credentials.DemoPassword
    ASPNETCORE_ENVIRONMENT = 'Development'
    ASPNETCORE_URLS = 'http://127.0.0.1:5212'
    ConnectionStrings__DefaultConnection = "Host=127.0.0.1;Port=55432;Database=minx_demo_qa;Username=minx_demo;Password=$($credentials.DbPassword)"
    Jwt__Issuer = 'minx-local-demo'
    Jwt__Audience = 'minx-local-demo-client'
    Jwt__Key = $credentials.JwtKey
}
$previousEnvironment = @{}
try {
    foreach ($entry in $environmentValues.GetEnumerator()) {
        $previousEnvironment[$entry.Key] = [Environment]::GetEnvironmentVariable($entry.Key, 'Process')
        [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, 'Process')
    }
    $setupProject = Join-Path $PSScriptRoot 'MinX.DemoSetup.csproj'
    & $dotnetCommand restore $setupProject --source 'https://api.nuget.org/v3/index.json'
    if ($LASTEXITCODE -ne 0) { throw 'Demo dependency restore failed.' }
    & $dotnetCommand run --project $setupProject -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Migration or demo account setup failed.' }

    $appProject = Join-Path $repoRoot 'MinXEnterpriseCommunications/MinXEnterpriseCommunications.csproj'
    $appDirectory = Join-Path $stateRoot 'api'
    & $dotnetCommand publish $appProject -c Release --no-build --no-restore -o $appDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Publishing the isolated demo API failed.' }
    $appDll = Join-Path $appDirectory 'MinXEnterpriseCommunications.dll'
    $apiProcess = Start-Process -FilePath $dotnetCommand -ArgumentList ('"' + $appDll + '"') -WorkingDirectory $appDirectory -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $stateRoot 'api.stdout.log') -RedirectStandardError (Join-Path $stateRoot 'api.stderr.log')
    [PSCustomObject]@{ ApiPid = $apiProcess.Id; PostgresBin = $pgBin; StateDirectory = $stateRoot; BaseUrl = 'http://127.0.0.1:5212' } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $stateRoot 'processes.json') -Encoding utf8
}
finally {
    foreach ($entry in $previousEnvironment.GetEnumerator()) {
        [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, 'Process')
    }
}

$deadline = [DateTime]::UtcNow.AddSeconds(30)
do {
    if ($apiProcess.HasExited) { throw "API exited unexpectedly; see $stateRoot/api.stderr.log" }
    try {
        $health = Invoke-WebRequest -Uri 'http://127.0.0.1:5212/health' -TimeoutSec 2
        if ($health.StatusCode -eq 200) { break }
    }
    catch { Start-Sleep -Milliseconds 250 }
} while ([DateTime]::UtcNow -lt $deadline)
if ($null -eq $health -or $health.StatusCode -ne 200) { throw 'API health check timed out.' }
Write-Output 'Demo ready: http://127.0.0.1:5212/swagger'
Write-Output 'Demo username: minx.demo'
Write-Output ('Demo credentials file: ' + $credentialsPath)
Write-Output ('Local state and logs: ' + $stateRoot)
