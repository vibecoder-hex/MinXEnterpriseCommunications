namespace MinXEnterpriseCommunications.Domain.Models;

public partial class ChatMember
{
    public Guid ChatMemberUuid { get; set; }

    public Guid UserUuid { get; set; }

    public Guid ChatUuid { get; set; }
    

    public virtual Chat Chat { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
