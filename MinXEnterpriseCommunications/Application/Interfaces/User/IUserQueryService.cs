using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserQueryService
{
    Task<Result<UserProfileDto>> GetProfile(string username);
    Task<Result<List<UserSearchItemDto>>> SearchUsersByUsername(string username, CancellationToken cancellationToken = default);
}
