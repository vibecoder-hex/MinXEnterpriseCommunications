using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserQueryRepository
{
    Task<UserProfileDto?> GetUserProfileDataByUsername(string username);
    Task<User?> GetUserByUsername(string username);
}

public interface IUserCommandRepository
{
    Task AddUser(User user);
    Task SaveChanges();
}