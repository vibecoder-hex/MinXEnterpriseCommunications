using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly ILogger<AuthenticationService> _logger;
    private readonly IUserQueryRepository _userRepository;
    private readonly ITokenProvider _tokenProvider;
    
    public AuthenticationService(ILogger<AuthenticationService> logger, ITokenProvider tokenProvider, IUserQueryRepository userRepository)
    { 
        _logger = logger;
        _tokenProvider = tokenProvider;
        _userRepository = userRepository;
    }

    public async Task<AuthenticationResult> Login(LoginDto loginDto)
    {
        var user = await _userRepository.GetUserByUsername(loginDto.Username);
        if (user == null)
            return new UserNotFound(loginDto.Username,"Unknown user");

        if (loginDto.Password != user.PasswordHash)
            return new IncorrectPassword("Invalid password");

        string token = _tokenProvider.GetToken(user);
        _logger.LogInformation($"Token: {token}");
        
        return token;
    }
}