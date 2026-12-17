using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IContactQueryRepository
{
    Task<ContactUserDto?> GetContactUserByUuid(Guid userUuid, CancellationToken cancellationToken = default);
    Task<List<ContactDto>> GetContacts(Guid ownerUuid, CancellationToken cancellationToken = default);
}

public interface IContactCommandRepository
{
    Task<ContactCommandResult> AddContact(Contact contact, CancellationToken cancellationToken = default);
    Task<bool> DeleteContact(Guid contactUuid, Guid ownerUuid, CancellationToken cancellationToken = default);
}
