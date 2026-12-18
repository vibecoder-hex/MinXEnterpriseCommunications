using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class UserQueryService : IUserQueryService
{
    private readonly IUserQueryRepository _userQueryRepository;

    public UserQueryService(IUserQueryRepository userQueryRepository)
    {
        _userQueryRepository = userQueryRepository;
    }

    public async Task<UserQueryResult> GetProfile(string username)
    {
        var existingUser = await _userQueryRepository.GetUserProfileDataByUsername(username);
        if (existingUser == null)
            return new UserNotFound(username, "Unknown user");
        return existingUser;
    }

    public async Task<UserSearchResult> SearchUsersByUsername(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            return new InvalidUserSearch("Enter a username to search for.");

        var users = await _userQueryRepository.SearchUsersByUsername(username, cancellationToken);
        return users
            .Select(user => new UserSearchItemDto(user.UserUuid, user.Username, user.MediaUrl))
            .ToList();
    }
}

public class UserCommandService : IUserCommandService
{
    private readonly IUserQueryRepository _userQueryRepository;
    private readonly IUserCommandRepository _userCommandRepository;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UserCommandService(
        IUserQueryRepository userQueryRepository,
        IUserCommandRepository userCommandRepository,
        IPasswordHasher<User> passwordHasher)
    {
        _userQueryRepository = userQueryRepository;
        _userCommandRepository = userCommandRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserCommandResult> AddUser(AddUserDto dto)
    {
        var existingUser = await _userQueryRepository.GetUserByUsername(dto.Username);
        if (existingUser != null)
            return new IsExists(dto.Username, "User already exists");

        var user = new User
        {
            UserUuid = Guid.NewGuid(),
            Username = dto.Username,
            Email = string.IsNullOrEmpty(dto.Email) ? null : dto.Email,
            Role = UserRole.User,
            Status = UserStatus.Offline,
            PhoneNumber = dto.PhoneNumber,
            RegisterDate = DateOnly.FromDateTime(DateTime.UtcNow)
        };
        if (dto.Password.Length < 8)
            return new IncorrectPassword("Password must be at least 8 characters long");
        
        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        await _userCommandRepository.AddUser(user);
        await _userCommandRepository.SaveChanges();

        return new UserProfileDto(user.Username, user.Email, user.Role, user.PhoneNumber, user.MediaUrl);
    }
}
