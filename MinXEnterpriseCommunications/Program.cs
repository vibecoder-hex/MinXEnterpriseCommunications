using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Infrastructure;
using MinXEnterpriseCommunications.Infrastructure.Authentication;
using MinXEnterpriseCommunications.Infrastructure.Repositories;

const string chatHubPath = "/api/Chat";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddHttpLogging(o => { });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Вставьте JWT-токен, полученный в POST /api/Authentication (без префикса Bearer)"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(jwtOptions =>
    {
        jwtOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "")),
            ValidateIssuerSigningKey = true
        };

        jwtOptions.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // Browser WebSocket and Server-Sent Events requests cannot set the Authorization header.
                if (context.Request.Path.StartsWithSegments(chatHubPath) &&
                    !context.Request.Headers.ContainsKey("Authorization"))
                    context.Token = context.Request.Query["access_token"].ToString();

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IUserQueryRepository, UserQueryRepository>();
builder.Services.AddScoped<IUserCommandRepository, UserCommandRepository>();
builder.Services.AddScoped<IContactQueryRepository, ContactQueryRepository>();
builder.Services.AddScoped<IContactCommandRepository, ContactCommandRepository>();
builder.Services.AddScoped<IChatQueryRepository, ChatQueryRepository>();
builder.Services.AddScoped<IChatCommandRepository, ChatCommandRepository>();
builder.Services.AddScoped<IMessageQueryRepository, MessageQueryRepository>();
builder.Services.AddScoped<IMessageCommandRepository, MessageCommandRepository>();
builder.Services.AddScoped<ITokenProvider, JwtTokenProvider>();

builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
builder.Services.AddScoped<IUserCommandService, UserCommandService>();
builder.Services.AddScoped<IContactQueryService, ContactQueryService>();
builder.Services.AddScoped<IContactCommandService, ContactCommandService>();
builder.Services.AddScoped<IChatCommandService, ChatCommandService>();
builder.Services.AddScoped<IChatQueryService, ChatQueryService>();
builder.Services.AddScoped<IMessageQueryService, MessageQueryService>();
builder.Services.AddScoped<IMessageCommandService, MessageCommandService>();

var app = builder.Build();

app.MapControllers();

app.UseHttpLogging();

app.MapHub<ChatHub>(chatHubPath, options => options.CloseOnAuthenticationExpiration = true);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MinXDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => "Добро пожаловать в цифровой бункер");

app.Run();
