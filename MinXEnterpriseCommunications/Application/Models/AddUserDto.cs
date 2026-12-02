using System.ComponentModel.DataAnnotations;

namespace MinXEnterpriseCommunications.Application.Models;

public record AddUserDto(
    [Required, StringLength(256)] string Username,
    [Required, MinLength(8)] string Password,
    [Required, RegularExpression(@"\+?[0-9]{7,15}")] string PhoneNumber,
    [StringLength(512), RegularExpression(@"[^\s@]+@[^\s@.]+(?:\.[^\s@.]+)+")] string? Email = null);
