using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Infrastructure;
using Npgsql;

var connectionString = Environment.GetEnvironmentVariable("MINX_DEMO_CONNECTION")
    ?? throw new InvalidOperationException("MINX_DEMO_CONNECTION is required.");
var password = Environment.GetEnvironmentVariable("MINX_DEMO_PASSWORD")
    ?? throw new InvalidOperationException("MINX_DEMO_PASSWORD is required.");
var connection = new NpgsqlConnectionStringBuilder(connectionString);
if (connection.Host != "127.0.0.1" || connection.Port != 55432 || connection.Database != "minx_demo_qa")
    throw new InvalidOperationException("This tool only operates on the local minx_demo_qa database at port 55432.");

var options = new DbContextOptionsBuilder<MinXDbContext>()
    .UseNpgsql(connectionString, postgres =>
    {
        postgres.MapEnum<UserRole>("user_role");
        postgres.MapEnum<UserStatus>("user_status");
        postgres.MapEnum<MessageStatus>("message_status");
        postgres.MapEnum<ChatType>("chat_type");
    }).Options;

await using var db = new MinXDbContext(options);
await db.Database.MigrateAsync();

const string username = "minx.demo";
var user = await db.Users.SingleOrDefaultAsync(x => x.Username == username);
if (user is null)
{
    user = new User
    {
        UserUuid = Guid.Parse("f48bb7a3-86c6-48d4-94a2-e4be21c15870"),
        Username = username,
        Email = "minx-demo@example.test",
        PhoneNumber = "+70000000000",
        Role = UserRole.User,
        Status = UserStatus.Offline,
        RegisterDate = DateOnly.FromDateTime(DateTime.UtcNow)
    };
    db.Users.Add(user);
}

user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
await db.SaveChangesAsync();
Console.WriteLine("Migrations applied; local demo account prepared: minx.demo");
