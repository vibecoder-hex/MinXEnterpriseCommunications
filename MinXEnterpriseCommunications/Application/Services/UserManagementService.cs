using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Application.Services;

public class UserManagementService : IUserManagementService
{
    private readonly IUserQueryRepository _userQueryRepository;

    public UserManagementService(IUserQueryRepository userQueryRepository)
    {
        _userQueryRepository = userQueryRepository;
    }

    public async Task<UserManagementResult> GetProfile(string username)
    {
        var existingUser = await _userQueryRepository.GetUserProfileDataByUsername(username);
        if (existingUser == null)
            return new UserNotFound(username, "Unknown user");
        return existingUser;
    }
}