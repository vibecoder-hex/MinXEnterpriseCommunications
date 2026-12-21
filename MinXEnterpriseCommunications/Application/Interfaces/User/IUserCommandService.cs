using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserCommandService
{
    Task<Result<UserProfileDto>> AddUser(AddUserDto dto);
}
