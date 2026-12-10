using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserQueryService
{
    Task<UserQueryResult> GetProfile(string username);
    Task<UserSearchResult> SearchUsersByUsername(string username, CancellationToken cancellationToken = default);
}
