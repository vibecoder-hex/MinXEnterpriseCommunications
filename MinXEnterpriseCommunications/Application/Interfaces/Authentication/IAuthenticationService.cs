using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IAuthenticationService
{
    Task<AuthenticationResult> Login(LoginDto loginDto);
}

