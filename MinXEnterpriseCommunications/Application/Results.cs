using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application;

public record IncorrectPassword(string Error);
public record UserNotFound(string Username, string Error);

public union AuthenticationResult(string, IncorrectPassword, UserNotFound);
public union UserManagementResult(UserProfileDto, UserNotFound);