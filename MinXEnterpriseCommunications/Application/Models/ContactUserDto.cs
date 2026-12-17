using MinXEnterpriseCommunications.Domain.Enums;

namespace MinXEnterpriseCommunications.Application.Models;

public record ContactUserDto(string Username, string? Email, UserRole Role, UserStatus Status,
    string PhoneNumber, string? MediaUrl);
