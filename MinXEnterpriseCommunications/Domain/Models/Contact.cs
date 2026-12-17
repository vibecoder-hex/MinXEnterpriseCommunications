namespace MinXEnterpriseCommunications.Domain.Models;

public partial class Contact
{
    public Guid ContactUuid { get; set; }

    public Guid? OwnerUuid { get; set; }

    public Guid UserUuid { get; set; }

    public virtual User? Owner { get; set; }

    public virtual User User { get; set; } = null!;
}
