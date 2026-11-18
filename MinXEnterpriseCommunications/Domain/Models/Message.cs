using MinXEnterpriseCommunications.Domain.Enums;

namespace MinXEnterpriseCommunications.Domain.Models;

public partial class Message
{
    public Guid MessageUuid { get; set; }

    public string Text { get; set; } = null!;
    
    public MessageStatus Status { get; set; }

    public string? MediaUrl { get; set; }

    public DateTime SendingTime { get; set; }

    public Guid SenderUuid { get; set; }

    public Guid ChatUuid { get; set; }

    public virtual Chat ChatUu { get; set; } = null!;

    public virtual User SenderUu { get; set; } = null!;
}
