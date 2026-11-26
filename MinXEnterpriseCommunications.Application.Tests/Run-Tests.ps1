param(
    [string]$DotnetPath = 'dotnet',
    [string]$RestoreSource = 'https://api.nuget.org/v3/index.json'
)

$ErrorActionPreference = 'Stop'
$dotnetCommand = (Get-Command $DotnetPath -ErrorAction Stop).Source
$sdkVersion = & $dotnetCommand --version
if ($LASTEXITCODE -ne 0 -or [int]($sdkVersion.Split('.')[0]) -lt 11) {
    throw 'This solution requires .NET SDK 11 or later. Pass -DotnetPath with a compatible dotnet.exe.'
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$solutionPath = Join-Path $repositoryRoot 'MinXEnterpriseCommunications.sln'
$settingsPath = Join-Path $PSScriptRoot 'coverage.runsettings'
$resultsPath = Join-Path $PSScriptRoot 'bin/TestResults'
$previousDotnetRoot = $env:DOTNET_ROOT
try {
    $env:DOTNET_ROOT = Split-Path -Parent $dotnetCommand
    & $dotnetCommand restore $solutionPath --source $RestoreSource
    if ($LASTEXITCODE -ne 0) {
        throw "Package restore failed with exit code $LASTEXITCODE. Source: $RestoreSource"
    }
    & $dotnetCommand test $solutionPath --no-restore --configuration Release `
        --logger 'trx;LogFileName=application-tests.trx' `
        --results-directory $resultsPath `
        --collect 'XPlat Code Coverage' --settings $settingsPath
    if ($LASTEXITCODE -ne 0) {
        throw "Test run failed with exit code $LASTEXITCODE. See output and $resultsPath."
    }
    Write-Output "Test results: $resultsPath"
}
finally {
    $env:DOTNET_ROOT = $previousDotnetRoot
}
