param(
    [string]$BaseUrl = 'http://127.0.0.1:5212',
    [string]$StateDirectory = (Join-Path $PSScriptRoot 'bin/demo-state'),
    [string]$OutputPath = (Join-Path $PSScriptRoot 'bin/demo-state/http-checks.json')
)

$ErrorActionPreference = 'Stop'
if ($BaseUrl -ne 'http://127.0.0.1:5212') { throw 'This script targets only the local MinX demo.' }
$credentialsPath = Join-Path ([IO.Path]::GetFullPath($StateDirectory)) 'local-credentials.json'
$credentials = Get-Content -LiteralPath $credentialsPath -Raw | ConvertFrom-Json
if ([string]::IsNullOrWhiteSpace($credentials.DemoPassword)) {
    throw 'The local demo credentials file does not contain a demo password.'
}
$checks = [Collections.Generic.List[object]]::new()

function Add-Check([string]$Name, [int]$Expected, $Response) {
    $checks.Add([PSCustomObject]@{
        Name = $Name
        ExpectedStatus = $Expected
        ActualStatus = [int]$Response.StatusCode
        Passed = ([int]$Response.StatusCode -eq $Expected)
    })
}
function Send-Login([string]$Username, [string]$Password) {
    $body = @{ username = $Username; password = $Password } | ConvertTo-Json -Compress
    Invoke-WebRequest -Method Post -Uri "$BaseUrl/api/Authentication" -ContentType 'application/json' -Body $body -SkipHttpErrorCheck -TimeoutSec 10
}

$health = Invoke-WebRequest -Uri "$BaseUrl/health" -SkipHttpErrorCheck -TimeoutSec 10
Add-Check 'Health endpoint' 200 $health
$swagger = Invoke-WebRequest -Uri "$BaseUrl/swagger/v1/swagger.json" -SkipHttpErrorCheck -TimeoutSec 10
Add-Check 'OpenAPI document' 200 $swagger
$anonymous = Invoke-WebRequest -Uri "$BaseUrl/api/User" -SkipHttpErrorCheck -TimeoutSec 10
Add-Check 'Profile without token' 401 $anonymous
$unknown = Send-Login 'minx.demo.missing' 'wrong-password'
Add-Check 'Unknown user' 404 $unknown
$wrong = Send-Login 'minx.demo' 'wrong-password'
Add-Check 'Incorrect password' 400 $wrong
$emptyPassword = Send-Login 'minx.demo' ''
Add-Check 'Empty password' 400 $emptyPassword
$nullBody = Invoke-WebRequest -Method Post -Uri "$BaseUrl/api/Authentication" -ContentType 'application/json' -Body 'null' -SkipHttpErrorCheck -TimeoutSec 10
Add-Check 'Null request body' 400 $nullBody
$malformed = Invoke-WebRequest -Method Post -Uri "$BaseUrl/api/Authentication" -ContentType 'application/json' -Body '{' -SkipHttpErrorCheck -TimeoutSec 10
Add-Check 'Malformed JSON' 400 $malformed

$login = Send-Login 'minx.demo' $credentials.DemoPassword
Add-Check 'Login with real stored password hash' 200 $login
if ($login.StatusCode -eq 200) {
    $token = ($login.Content | ConvertFrom-Json).Token
    if ([string]::IsNullOrEmpty($token)) { throw 'Login response did not contain a token.' }
    $profileResponse = Invoke-WebRequest -Uri "$BaseUrl/api/User" -Headers @{ Authorization = "Bearer $token" } -SkipHttpErrorCheck -TimeoutSec 10
    Add-Check 'Profile with issued JWT' 200 $profileResponse
    if ($profileResponse.StatusCode -eq 200) {
        $profile = $profileResponse.Content | ConvertFrom-Json
        $checks.Add([PSCustomObject]@{ Name = 'Profile belongs to demo user'; Passed = ($profile.Username -eq 'minx.demo') })
    }
    $invalidToken = Invoke-WebRequest -Uri "$BaseUrl/api/User" -Headers @{ Authorization = 'Bearer invalid-demo-token' } -SkipHttpErrorCheck -TimeoutSec 10
    Add-Check 'Profile with invalid token' 401 $invalidToken
}

$result = [PSCustomObject]@{
    CheckedAtUtc = [DateTime]::UtcNow.ToString('o')
    BaseUrl = $BaseUrl
    Total = $checks.Count
    Passed = @($checks | Where-Object Passed).Count
    Failed = @($checks | Where-Object { !$_.Passed }).Count
    Checks = $checks
    Note = 'Manual HTTP smoke checks with local PostgreSQL, real password hashing and JWT. Tokens and connection secrets are omitted.'
}
$outputFile = [IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Path (Split-Path -Parent $outputFile) -Force > $null
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $outputFile -Encoding utf8
$checks | Format-Table Name,ExpectedStatus,ActualStatus,Passed -AutoSize
Write-Output ("HTTP checks: $($result.Passed)/$($result.Total); report: $outputFile")
if ($result.Failed -ne 0) { throw 'One or more HTTP smoke checks failed.' }
