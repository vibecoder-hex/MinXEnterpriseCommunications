using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;
using Npgsql;

namespace MinXEnterpriseCommunications.Infrastructure.Repositories;

public class ContactQueryRepository : IContactQueryRepository
{
    private readonly MinXDbContext _dbContext;

    public ContactQueryRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ContactUserDto?> GetContactUserByUuid(Guid userUuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.UserUuid == userUuid)
            .Select(user => new ContactUserDto(
                user.Username,
                user.Email,
                user.Role,
                user.Status,
                user.PhoneNumber,
                user.MediaUrl))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<ContactDto>> GetContacts(Guid ownerUuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Contacts
            .AsNoTracking()
            .Where(contact => contact.OwnerUuid == ownerUuid)
            .OrderBy(contact => contact.User.Username)
            .Select(contact => new ContactDto(
                contact.ContactUuid,
                contact.UserUuid,
                new ContactUserDto(
                    contact.User.Username,
                    contact.User.Email,
                    contact.User.Role,
                    contact.User.Status,
                    contact.User.PhoneNumber,
                    contact.User.MediaUrl)))
            .ToListAsync(cancellationToken);
    }
}

public class ContactCommandRepository : IContactCommandRepository
{
    private readonly MinXDbContext _dbContext;

    public ContactCommandRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ContactCommandResult> AddContact(Contact contact, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.Contacts.AddAsync(contact, cancellationToken);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return contact.ContactUuid;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "idx_unq_contact_owner_user" })
        {
            entry.State = EntityState.Detached;
            return new ContactAlreadyExists(contact.UserUuid, "Contact already exists.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_contact_user" or "fk_contact_owner" } error)
        {
            entry.State = EntityState.Detached;
            var userUuid = error.ConstraintName == "fk_contact_owner" ? contact.OwnerUuid.GetValueOrDefault() : contact.UserUuid;
            return new ContactUserNotFound(userUuid, "Unknown user");
        }
    }

    public async Task<bool> DeleteContact(Guid contactUuid, Guid ownerUuid,
        CancellationToken cancellationToken = default)
    {
        var contact = await _dbContext.Contacts
            .FirstOrDefaultAsync(contact => contact.ContactUuid == contactUuid
                && contact.OwnerUuid == ownerUuid, cancellationToken);
        if (contact == null)
            return false;

        _dbContext.Contacts.Remove(contact);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
