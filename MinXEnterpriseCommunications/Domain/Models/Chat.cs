using MinXEnterpriseCommunications.Domain.Enums;

namespace MinXEnterpriseCommunications.Domain.Models;

public partial class Chat
{
    public Guid ChatUuid { get; set; }

    public DateTime CreationTime { get; set; }

    public string? Name { get; set; }

    public string? MediaUrl { get; set; }
    
    public ChatType Type { get; set; }

    public virtual ICollection<ChatMember> ChatMembers { get; set; } = new List<ChatMember>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}
