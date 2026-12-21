using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IAuthenticationService
{
    Task<Result<string>> Login(LoginDto loginDto);
}

