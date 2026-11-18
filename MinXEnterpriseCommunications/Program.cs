using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddHttpLogging(o => { });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContextPool<MinXDbContext>(option =>
    option.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        o =>
        {
            o.MapEnum<UserRole>("user_role");
            o.MapEnum<UserStatus>("user_status");
            o.MapEnum<MessageStatus>("message_status");
            o.MapEnum<ChatType>("chat_type");
        }));

var app = builder.Build();

app.UseHttpLogging();

app.MapHub<ChatHub>("/Chat");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => "Добро пожаловать в цифровой бункер");

app.Run();