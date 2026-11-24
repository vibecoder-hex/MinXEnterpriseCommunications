using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserManagementService
{
    Task<UserManagementResult> GetProfile(string username);
}