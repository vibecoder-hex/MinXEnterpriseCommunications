using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class ContactQueryService : IContactQueryService
{
    private readonly IContactQueryRepository _contactQueryRepository;

    public ContactQueryService(IContactQueryRepository contactQueryRepository)
    {
        _contactQueryRepository = contactQueryRepository;
    }

    public async Task<ContactUserQueryResult> GetContactUserByUuid(Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        var contactUser = await _contactQueryRepository.GetContactUserByUuid(userUuid, cancellationToken);
        if (contactUser is null)
            return new ContactUserNotFound(userUuid, "Unknown user");
        return contactUser;
    }

    public async Task<List<ContactDto>> GetContacts(Guid ownerUuid, CancellationToken cancellationToken = default)
    {
        return await _contactQueryRepository.GetContacts(ownerUuid, cancellationToken);
    }
}
