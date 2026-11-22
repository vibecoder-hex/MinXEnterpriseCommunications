using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Infrastructure;
using MinXEnterpriseCommunications.Infrastructure.Authentication;
using MinXEnterpriseCommunications.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddHttpLogging(o => { });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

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
    });

builder.Services.AddScoped<IUserQueryRepository, UserQueryRepository>();
builder.Services.AddScoped<IUserCommandRepository, UserCommandRepository>();
builder.Services.AddScoped<ITokenProvider, JwtTokenProvider>();

var app = builder.Build();

app.MapControllers();

app.UseHttpLogging();

app.MapHub<ChatHub>("/Chat");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => "Добро пожаловать в цифровой бункер");

app.Run();