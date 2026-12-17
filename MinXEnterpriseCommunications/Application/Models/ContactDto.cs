namespace MinXEnterpriseCommunications.Application.Models;

public record AddContactDto(Guid UserUuid);
public record ContactDto(Guid ContactUuid, Guid UserUuid, ContactUserDto User);
