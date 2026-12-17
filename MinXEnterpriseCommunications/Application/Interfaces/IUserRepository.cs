using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserQueryRepository
{
    Task<bool> UsersExist(Guid[] userUuids);
    Task<UserProfileDto?> GetUserProfileDataByUsername(string username);
    Task<User?> GetUserByUsername(string username);
    Task<List<User>> SearchUsersByUsername(string username, CancellationToken cancellationToken = default);
}

public interface IUserCommandRepository
{
    Task AddUser(User user);

    /// <summary>
    /// Returns a tracked user, so changes to its properties are persisted by <see cref="SaveChanges"/>.
    /// </summary>
    Task<User?> GetUserForUpdate(string username);

    Task SaveChanges();
}
