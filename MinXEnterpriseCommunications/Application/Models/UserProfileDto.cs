using MinXEnterpriseCommunications.Domain.Enums;

namespace MinXEnterpriseCommunications.Application.Models;

public record UserProfileDto(string Username, string? Email, UserRole Role, string PhoneNumber, string? MediaUrl);