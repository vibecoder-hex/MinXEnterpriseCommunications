using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IUserQueryRepository _userRepository;
    private readonly ITokenProvider _tokenProvider;
    private readonly IPasswordHasher<User> _passwordHasher;
    
    public AuthenticationService(ITokenProvider tokenProvider, IUserQueryRepository userRepository, IPasswordHasher<User> passwordHasher)
    { 
        _tokenProvider = tokenProvider;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    private bool IsValidPasswordHash(User user, string passwordHash, string providedPassword)
    {
        var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, passwordHash, providedPassword);
        switch (passwordVerificationResult)
        {
            case PasswordVerificationResult.Success:
                return true;
            case PasswordVerificationResult.Failed:
                return false;
            case PasswordVerificationResult.SuccessRehashNeeded:
                return true;
            default:
                return false;
        }
    }

    public async Task<AuthenticationResult> Login(LoginDto loginDto)
    {
        var user = await _userRepository.GetUserByUsername(loginDto.Username);
        if (user == null)
            return new UserNotFound(loginDto.Username,"Unknown user");
        
        if (!IsValidPasswordHash(user, user.PasswordHash, loginDto.Password))
            return new IncorrectPassword("Invalid password");

        string token = _tokenProvider.GetToken(user);
        return token;
    }
}