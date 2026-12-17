namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IContactCommandService
{
    Task<ContactCommandResult> AddContact(Guid ownerUuid, Guid userUuid, CancellationToken cancellationToken = default);
    Task<DeleteContactResult> DeleteContact(Guid contactUuid, Guid ownerUuid, CancellationToken cancellationToken = default);
}
