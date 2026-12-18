using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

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

public class ContactCommandService : IContactCommandService
{
    private readonly IContactCommandRepository _contactCommandRepository;

    public ContactCommandService(IContactCommandRepository contactCommandRepository)
    {
        _contactCommandRepository = contactCommandRepository;
    }

    public async Task<ContactCommandResult> AddContact(Guid ownerUuid, Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        if (ownerUuid == Guid.Empty || userUuid == Guid.Empty || ownerUuid == userUuid)
            return new InvalidContact("A contact requires two distinct users.");

        var contact = new Contact
        {
            ContactUuid = Guid.NewGuid(),
            OwnerUuid = ownerUuid,
            UserUuid = userUuid
        };

        return await _contactCommandRepository.AddContact(contact, cancellationToken);
    }

    public async Task<DeleteContactResult> DeleteContact(Guid contactUuid, Guid ownerUuid,
        CancellationToken cancellationToken = default)
    {
        if (!await _contactCommandRepository.DeleteContact(contactUuid, ownerUuid, cancellationToken))
            return new ContactNotFound(contactUuid, "Contact not found.");

        return contactUuid;
    }
}
