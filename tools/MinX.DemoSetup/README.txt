MinX local API demonstration

This optional command-line helper prepares a separate local PostgreSQL database,
applies the application's existing EF migrations and seeds one fictitious account
using the actual ASP.NET Core PasswordHasher<User>. It does not add a registration
endpoint or change authentication service behavior.

Requirements: .NET SDK 11+, PostgreSQL 17 Windows binaries, PowerShell 7.
PostgreSQL Windows binaries: https://www.postgresql.org/download/windows/

From the repository root:
  & ./tools/MinX.DemoSetup/Start-Demo.ps1 -PostgresBin 'C:/path/to/pgsql/bin' -DotnetPath 'C:/path/to/dotnet/dotnet.exe'
  & ./tools/MinX.DemoSetup/Check-Demo.ps1

Open http://127.0.0.1:5212/swagger
Start-Demo prints the path to local-credentials.json in the state directory.
Read DemoPassword from that local file. In POST /api/Authentication, enter
username minx.demo and that generated password. There is no shared default password.
Copy the returned token into Swagger's Authorize field, then call GET /api/User.
The demo account is fictitious and intended only for the isolated local demo DB.

Stop the demo:
  & ./tools/MinX.DemoSetup/Stop-Demo.ps1

The default state directory is tools/MinX.DemoSetup/bin/demo-state and is excluded
by the existing bin/ git ignore. Pass the same -StateDirectory to Start/Check/Stop
when using a custom state folder.
Generated DB credentials, the signing key, database files, PIDs and logs stay there.
They must not be committed or copied into reports. Check-Demo saves only status
results and omits JWTs, database credentials and request/response bodies.

The server binds PostgreSQL to 127.0.0.1:55432 and the API to 127.0.0.1:5212.
The API runs from a published copy in the state directory so its DLLs do not
lock the main project's build output while tests or Rider builds run.
The seed helper refuses to use other hosts, ports or databases than minx_demo_qa.
It resets only the minx.demo account inside that local database on each run.
Start-Demo refuses to replace an API already listening on port 5212.
Stop-Demo checks the recorded API process command before stopping it and uses
pg_ctl to stop only the database instance belonging to the specified state folder.

Check-Demo is an optional HTTP smoke script, separate from the xUnit package.
The automated unit-test scope remains Application.Services.
