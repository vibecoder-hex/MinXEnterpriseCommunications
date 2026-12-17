using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXTests.Application.Services;

public class ContactCommandServiceTests
{
    private readonly Mock<IContactCommandRepository> _contactCommandRepository = new(MockBehavior.Strict);
    private readonly ContactCommandService _sut;

    public ContactCommandServiceTests()
    {
        _sut = new ContactCommandService(_contactCommandRepository.Object);
    }

    [Fact]
    public async Task AddContact_FoundUser_SavesContactForOwner()
    {
        var ownerUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        _contactCommandRepository
            .Setup(r => r.AddContact(It.Is<Contact>(contact =>
                contact.OwnerUuid == ownerUuid && contact.UserUuid == userUuid), default))
            .ReturnsAsync((Contact contact, CancellationToken _) => (ContactCommandResult)contact.ContactUuid);

        var result = await _sut.AddContact(ownerUuid, userUuid);

        Assert.NotEqual(Guid.Empty, Assert.IsType<Guid>(result.Value));
    }

    [Fact]
    public async Task AddContact_SameUser_DoesNotSaveContact()
    {
        var userUuid = Guid.NewGuid();

        var result = await _sut.AddContact(userUuid, userUuid);

        Assert.IsType<InvalidContact>(result.Value);
        _contactCommandRepository.VerifyNoOtherCalls();
    }
}
