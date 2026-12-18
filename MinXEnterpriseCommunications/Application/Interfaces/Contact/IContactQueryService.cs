using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IContactQueryService
{
    Task<ContactUserQueryResult> GetContactUserByUuid(Guid userUuid, CancellationToken cancellationToken = default);
    Task<List<ContactDto>> GetContacts(Guid ownerUuid, CancellationToken cancellationToken = default);
}
