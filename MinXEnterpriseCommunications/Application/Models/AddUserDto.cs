namespace MinXEnterpriseCommunications.Application.Models;

public record AddUserDto(string Username, string Password, string PhoneNumber, string? Email = null);
