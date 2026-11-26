using MinXEnterpriseCommunications.Application.Interfaces;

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
}
