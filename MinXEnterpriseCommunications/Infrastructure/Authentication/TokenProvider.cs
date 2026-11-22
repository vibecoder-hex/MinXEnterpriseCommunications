using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Infrastructure.Authentication;

public interface ITokenProvider
{
    string GetToken(User user);
}

public class JwtTokenProvider : ITokenProvider
{
    private readonly ILogger<JwtTokenProvider> _logger;
    private readonly IConfiguration _configuration;

    public JwtTokenProvider(ILogger<JwtTokenProvider> logger,  IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public string GetToken(User user)
    {
        var claims = new Claim[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserUuid.ToString()),
            new Claim(ClaimTypes.Name, user.Username)
        };
        
        var jwtToken = new JwtSecurityToken(
            issuer: _configuration["JWT:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "")),
                SecurityAlgorithms.HmacSha256));
        
        return new JwtSecurityTokenHandler().WriteToken(jwtToken);
    }
}