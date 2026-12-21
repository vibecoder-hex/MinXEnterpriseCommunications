using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IUserQueryRepository _userRepository;
    private readonly IUserCommandRepository _userCommandRepository;
    private readonly ITokenProvider _tokenProvider;
    private readonly IPasswordHasher<User> _passwordHasher;
    
    public AuthenticationService(
        ITokenProvider tokenProvider,
        IUserQueryRepository userRepository,
        IUserCommandRepository userCommandRepository,
        IPasswordHasher<User> passwordHasher)
    { 
        _tokenProvider = tokenProvider;
        _userRepository = userRepository;
        _userCommandRepository = userCommandRepository;
        _passwordHasher = passwordHasher;
    }

    private PasswordVerificationResult VerifyPassword(User user, string providedPassword)
    {
        var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, providedPassword);
        return passwordVerificationResult switch
        {
            PasswordVerificationResult.Success => PasswordVerificationResult.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationResult.SuccessRehashNeeded,
            _ => PasswordVerificationResult.Failed
        };
    }

    private async Task RehashPassword(User user, string providedPassword)
    {
        // The query repository returns an untracked entity, so a tracked copy is needed
        // to persist the new hash.
        var trackedUser = await _userCommandRepository.GetUserForUpdate(user.Username);
        if (trackedUser == null)
            return;

        trackedUser.PasswordHash = _passwordHasher.HashPassword(trackedUser, providedPassword);
        await _userCommandRepository.SaveChanges();
    }

    public async Task<Result<string>> Login(LoginDto loginDto)
    {
        var user = await _userRepository.GetUserByUsername(loginDto.Username);
        if (user == null)
            return Result<string>.Failure($"Unknown user {loginDto.Username}", ErrorType.NotFound);

        var passwordVerificationResult = VerifyPassword(user, loginDto.Password);
        if (passwordVerificationResult == PasswordVerificationResult.Failed)
            return Result<string>.Failure("Invalid password");

        // The stored hash was created with outdated hashing parameters: the password is valid,
        // but it should be rehashed with the current ones.
        if (passwordVerificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            await RehashPassword(user, loginDto.Password);

        string token = _tokenProvider.GetToken(user);
        return Result<string>.Success(token);
    }
}
