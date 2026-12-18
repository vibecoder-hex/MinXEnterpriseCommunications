using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IUserCommandService
{
    Task<UserCommandResult> AddUser(AddUserDto dto);
}
