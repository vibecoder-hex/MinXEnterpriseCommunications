using MinXEnterpriseCommunications.Domain.Enums;

namespace MinXEnterpriseCommunications.Domain.Models;

public partial class User
{
    public Guid UserUuid { get; set; }

    public string Username { get; set; } = null!;

    public string? Email { get; set; }
    
    public UserRole Role { get; set; }
    
    public UserStatus Status { get; set; }

    public string PhoneNumber { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateOnly RegisterDate { get; set; }

    public string? MediaUrl { get; set; }

    public virtual ICollection<ChatMember> ChatMembers { get; set; } = new List<ChatMember>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}
