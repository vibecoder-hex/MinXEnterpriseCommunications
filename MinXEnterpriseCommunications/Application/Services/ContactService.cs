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

    public async Task<Result<ContactUserDto>> GetContactUserByUuid(Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        var contactUser = await _contactQueryRepository.GetContactUserByUuid(userUuid, cancellationToken);
        if (contactUser is null)
            return Result<ContactUserDto>.Failure("Unknown user", ErrorType.NotFound);
        return Result<ContactUserDto>.Success(contactUser);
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

    public async Task<Result<Guid>> AddContact(Guid ownerUuid, Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        if (ownerUuid == Guid.Empty || userUuid == Guid.Empty || ownerUuid == userUuid)
            return Result<Guid>.Failure("A contact requires two distinct users.");

        var contact = new Contact
        {
            ContactUuid = Guid.NewGuid(),
            OwnerUuid = ownerUuid,
            UserUuid = userUuid
        };

        var status = await _contactCommandRepository.AddContact(contact, cancellationToken);
        return status switch
        {
            ContactInsertStatus.Added => Result<Guid>.Success(contact.ContactUuid),
            ContactInsertStatus.AlreadyExists => Result<Guid>.Failure("Contact already exists.", ErrorType.Conflict),
            ContactInsertStatus.UserNotFound => Result<Guid>.Failure("Unknown user", ErrorType.NotFound),
            _ => throw new InvalidOperationException($"Unknown contact insert status: {status}")
        };
    }

    public async Task<Result<Guid>> DeleteContact(Guid contactUuid, Guid ownerUuid,
        CancellationToken cancellationToken = default)
    {
        if (!await _contactCommandRepository.DeleteContact(contactUuid, ownerUuid, cancellationToken))
            return Result<Guid>.Failure("Contact not found.", ErrorType.NotFound);

        return Result<Guid>.Success(contactUuid);
    }
}
