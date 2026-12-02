# MinXEnterpriseCommunications

Small chat/auth application with an ASP.NET Core API, Postgres, and a Vue web client.

## Code style

- Strictly follow the project owner's code style. Before writing or editing code, review comparable owner-written files in the same project and layer. Apply the owner's previously established style preferences when available. Explicit preferences from the owner take precedence over examples in the repository.
- Adapt all code you generate or modify to that style, including previously generated code you touch. Match naming, formatting, declaration order, and implementation patterns. Review the diff for consistency before finishing and keep style edits within the scope of the task.

## Projects

- `MinXEnterpriseCommunications/` — Web API (`net11.0`, .NET 11 SDK, C# 15, top-level `Program.cs`, manual DI). Folders are the layers: `Domain/` (entities, PG-mapped enums), `Application/` (interfaces, DTO records, services, `Results.cs` unions), `Infrastructure/` (EF context, repositories, JWT provider, `ChatHub`, migrations), `Presentation/Controllers/`.
- `WebClient/` — Vue 3 frontend with TypeScript, Vite, and Vue Router. `src/main.ts` mounts `App.vue` and registers `src/router/index.ts`. The current scaffold renders the starter page and runs independently of the API.
- `SQLFiles/` — `DDLScript.sql` (schema + PG enum types) and `DataScript.sql` (generated seed data).

## Commands

```bash
dotnet build MinXEnterpriseCommunications.sln
dotnet run --project MinXEnterpriseCommunications --launch-profile http   # http://localhost:5212, Swagger in Development
docker compose -f compose.dev.yaml up -d                                  # Postgres only, host port 5433
docker compose -f compose.prod.yaml up --build                            # API image on :8080
```

Run the frontend commands from `WebClient/` with Node.js `^22.18.0 || >=24.12.0` as specified in `package.json`.

```bash
npm ci              # install dependencies from package-lock.json
npm run dev         # start the Vite development server
npm run build       # type-check and build for production
```

- Frontend linting uses Oxlint and ESLint, and formatting uses Prettier. `npm run lint` applies lint fixes and `npm run format` rewrites files under `src/`.
- Backend tests live in `MinXTests/` (xunit + Moq, project references the web project). Verify backend changes with `dotnet build MinXEnterpriseCommunications.sln` and `dotnet test MinXTests`.
- `Application` unions (`AuthenticationResult`, `UserManagementResult`) box the wrapper, not the payload: assert with `Assert.IsType<T>(result.Value)`, never `Assert.IsType<T>(result)`.
- EF CLI: `dotnet ef migrations list --project MinXEnterpriseCommunications` (needs the dev DB up). The installed tool (10.x) is older than EF runtime 11 and only prints a warning.

## Configuration

- `appsettings*.json` intentionally contain no DB/JWT settings. `ConnectionStrings:DefaultConnection` and `Jwt:Issuer`/`Jwt:Audience`/`Jwt:Key` come from user secrets (`UserSecretsId` `6d06394f-db55-4623-8180-c32154663052`) or env vars (`ConnectionStrings__DefaultConnection`, `Jwt__Key`, ...). Startup and `/health` work without them; DB and token endpoints fail at runtime.
- Dev connection string targets `localhost:5433`; credentials live in the untracked root `.env` (`MinXDb` / `vibecoderhex`). `.env` is excluded by `.dockerignore` but **not** `.gitignore` — never commit it.
- Config keys must be spelled exactly. The local secret currently has `Jwt:Audence` (typo), so tokens get no audience and every `[Authorize]` call returns 401; fix it if auth fails.

## Database and EF

- Npgsql maps Postgres enum types; every enum used by an entity must be registered with `o.MapEnum<T>("pg_type")` in `Program.cs` (`user_role`, `user_status`, `message_status`, `chat_type` today).
- `MinXDbContext` maps snake_case table/column names explicitly (`HasColumnName`); new entities need the same explicit mapping.
- Migration state is broken — do not trust it:
  - `dotnet ef migrations list` reports only `20261118214337_Initial`.
  - `20261122195411_renamed enum fields.cs` has no `.Designer.cs`/`[Migration]` attribute, so EF ignores it.
  - The live DB's `__EFMigrationsHistory` contains `20261121134100_Rename enum-typed columns`, which has no file.
  - `Initial` creates PascalCase columns (`Type`, `Role`, `Status`), while the live DB uses the snake_case schema from `SQLFiles/DDLScript.sql`.
  Treat `DDLScript.sql` + the actual DB as schema truth; verify with `psql` before assuming `dotnet ef database update` reproduces production shape.
- `DataScript.sql` users have bcrypt `$2b$12$...` hashes, but `AuthenticationService` uses ASP.NET Core `PasswordHasher<User>` (PBKDF2). Seeded users cannot log in, and there is no registration endpoint — generate a compatible hash to test login.

## API conventions

- Routes: `POST /api/Authentication` (`{ username, password }`), `GET /api/User` (Bearer; reads `ClaimTypes.Name`), `GET /health`; SignalR hub at `/Chat` (capital C, unauthenticated, groups keyed by username).
- Expected failures are returned as C# 15 `union` types in `Application/Results.cs` and switched on by payload type in controllers. Follow that pattern instead of throwing.
- Guid keys carry a `Uuid` suffix (`UserUuid`, `ChatUuid`, `MessageUuid`, `ChatMemberUuid`); API models are `record` DTOs.
- Build emits NU1608 warnings because EF Core 11.0.0 and `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0-rc.3 pin different versions. Expected; don't chase it unless upgrading.
