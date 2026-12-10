MinX Application unit tests

Scope: AuthenticationService.Login and UserManagementService.GetProfile.
Framework: xUnit (xunit.v3 package), Moq, VSTest, coverlet.collector.
Requires: .NET SDK 11 or later, C# 15 support, NuGet access for restore.
No running database, HTTP server, Redis, Docker or configuration secrets are required.

From the repository root in PowerShell:
  & ./MinXEnterpriseCommunications.Application.Tests/Run-Tests.ps1

For a portable SDK:
  & ./MinXEnterpriseCommunications.Application.Tests/Run-Tests.ps1 -DotnetPath 'C:/path/to/dotnet/dotnet.exe'

Or run directly:
  dotnet restore MinXEnterpriseCommunications.sln --source https://api.nuget.org/v3/index.json
  dotnet test MinXEnterpriseCommunications.sln --no-restore -c Release --logger "trx;LogFileName=application-tests.trx" --results-directory MinXEnterpriseCommunications.Application.Tests/bin/TestResults --collect:"XPlat Code Coverage" --settings MinXEnterpriseCommunications.Application.Tests/coverage.runsettings

The helper explicitly restores from nuget.org; use -RestoreSource for a different feed.
This avoids changing the user's global NuGet settings.

TRX and Cobertura output is placed under bin/TestResults, which is already ignored by git.
Coverage includes only MinXEnterpriseCommunications.Application.Services.*.
It does not describe coverage of the whole application or correctness of dependencies.

Tests marked Category=CurrentBehavior document unvalidated inputs in the current code.
Passing these tests does NOT establish that empty/null input is correctly validated.
Empty credentials can reach token generation when mocked dependencies accept them.
Null DTO currently throws NullReferenceException. Changes to these behaviors should
follow an agreed validation contract and be accompanied by updated tests.

IPasswordHasher<User> and ITokenProvider are mocked. These tests do not validate
real password hashing, JWT claims, expiry, signatures, database queries, SQL injection
protection, authorization rules, HTTP status codes, or SignalR delivery.

The production project is referenced directly. No business logic is copied into tests.
No production source files were changed to make tests pass.
