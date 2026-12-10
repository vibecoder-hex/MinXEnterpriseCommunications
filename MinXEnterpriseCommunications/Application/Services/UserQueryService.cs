using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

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
