# MinXEnterpriseCommunications

ASP.NET Core API, PostgreSQL, and a Vue client for registration, sign-in, and user profiles. The API also delivers direct messages through SignalR.

## Code style

- Strictly follow the project owner's code style. Before writing or editing code, review comparable owner-written files in the same project and layer. Apply the owner's previously established style preferences when available. Explicit preferences from the owner take precedence over examples in the repository.
- Adapt all code you generate or modify to that style, including previously generated code you touch. Match naming, formatting, declaration order, and implementation patterns. Review the diff for consistency before finishing and keep style edits within the scope of the task.

## Projects

- `MinXEnterpriseCommunications/` contains the API (`net11.0`, .NET 11 SDK, C# 15). Register services in the top-level `Program.cs`. Entities and PostgreSQL-mapped enums live in `Domain/`. Interfaces, DTO records, services, and result unions live in `Application/`. EF Core, repositories, JWT issuance, migrations, and `ChatHub` live in `Infrastructure/`. HTTP controllers live in `Presentation/Controllers/`.
- `MinXTests/` contains backend unit tests using xUnit and Moq.
- `WebClient/` contains the Vue client for registration, sign-in, and profiles. Chats, calls, and contacts currently render placeholders. See [client instructions](WebClient/AGENTS.md) for frontend conventions and verification.
- `SQLFiles/DDLScript.sql` is the standalone PostgreSQL schema script.

## Commands

```bash
dotnet build MinXEnterpriseCommunications.sln
dotnet test MinXTests
dotnet run --project MinXEnterpriseCommunications --launch-profile http   # http://localhost:5212, Swagger in Development
docker compose -f compose.dev.yaml up -d                                  # Postgres only, host port 5433
docker compose -f compose.prod.yaml up --build                            # API image on :8080
```

In service tests, assert the union payload with `Assert.IsType<T>(result.Value)`. The current unions are `AuthenticationResult`, `UserQueryResult`, and `UserCommandResult`.

## Configuration

- Configure `ConnectionStrings:DefaultConnection`, `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:Key` through ASP.NET Core user secrets or the environment. The environment variable names are `ConnectionStrings__DefaultConnection`, `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__Key`.
- `compose.dev.yaml` reads `DB_USER`, `DB_PASSWORD`, and `DB_NAME` from the Compose environment or the root `.env`. Use matching credentials in the API connection string and target `localhost:5433` when the API runs on the host. Keep `.env` out of commits. It is excluded from Docker builds and visible to Git.

## Database and EF

- Map snake_case tables and columns explicitly in `MinXDbContext`. Register PostgreSQL enum mappings with `MapEnum<T>` in `Program.cs`. The current types are `user_role`, `user_status`, `message_status`, and `chat_type`.
- The current initial migration, `20261201190408_Initial`, creates the snake_case schema and PostgreSQL enums. Keep the migration, its generated `.Designer.cs` metadata, and the model snapshot together.
- The dev Compose file starts PostgreSQL only. With the API connection string configured, use `dotnet ef database update --project MinXEnterpriseCommunications` to initialize an empty development database. Use `dotnet ef migrations list --project MinXEnterpriseCommunications --no-connect` to check which migrations EF discovers in the project.
- For a database initialized with `SQLFiles/DDLScript.sql` or an older migration, check its schema and `__EFMigrationsHistory` before applying the current migration. Both the script and the initial migration create the application schema.
- Register a test account through `POST /api/User` to exercise login. Registration stores a hash from ASP.NET Core `PasswordHasher<User>`. Login verifies that hash and updates it when the hasher requests a rehash.

## API conventions

- `POST /api/Authentication` takes `{ username, password }` and returns `200` with `{ token }`. An unknown user returns `404` and an incorrect password returns `400`. The JWT lasts 15 minutes. Its `ClaimTypes.NameIdentifier` is the user UUID and its `ClaimTypes.Name` is the username.
- `POST /api/User` registers a user and returns `201` with `UserProfileDto`. Invalid input returns `400` and a username already found by the service returns `409`. `AddUserDto` defines the username limit of 256 characters, minimum password length of eight, phone number of 7–15 digits with an optional leading `+`, and optional email of up to 512 characters.
- `GET /api/User/Profile` and its alias `GET /api/User` require a Bearer token and look up the profile by `ClaimTypes.Name`. Profile roles are JSON strings such as `"User"` and `"Admin"`. `GET /health` is public.
- SignalR is available at `/api/Chat` and requires authentication. `SendMessageToUser(targetUsername, message)` looks up the recipient by username and delivers `ReceiveMessage(senderUsername, message)` to the recipient's SignalR connections by UUID. The hub delivers directly without saving messages and closes connections when authentication expires.
- Return expected application failures through the C# 15 unions in `Application/Results.cs` and switch on payload types in controllers. Keep query repository reads untracked and use command repositories for tracked mutations and `SaveChanges`.
- Use the `Uuid` suffix for GUID keys, including `UserUuid`, `ChatUuid`, `MessageUuid`, and `ChatMemberUuid`. Define API DTOs as records.
