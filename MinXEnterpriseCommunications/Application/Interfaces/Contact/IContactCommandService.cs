namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IContactCommandService
{
    Task<Result<Guid>> AddContact(Guid ownerUuid, Guid userUuid, CancellationToken cancellationToken = default);
    Task<Result<Guid>> DeleteContact(Guid contactUuid, Guid ownerUuid, CancellationToken cancellationToken = default);
}
