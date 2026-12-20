using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class ContactCommandServiceTests
{
    private readonly Mock<IContactCommandRepository> _contacts = new(MockBehavior.Strict);
    private readonly ContactCommandService _sut;

    public ContactCommandServiceTests()
    {
        _sut = new ContactCommandService(_contacts.Object);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task AddContact_EmptyOrIdenticalUsers_DoesNotWrite(bool emptyOwner, bool emptyUser)
    {
        var userUuid = Guid.NewGuid();

        var result = await _sut.AddContact(emptyOwner ? Guid.Empty : userUuid, emptyUser ? Guid.Empty : userUuid, TestContext.Current.CancellationToken);

        Assert.IsType<InvalidContact>(result.Value);
        _contacts.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("success")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("invalid")]
    public async Task AddContact_ValidUsers_PassesContactAndPreservesRepositoryResult(string outcome)
    {
        var ownerUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        var contactUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        ContactCommandResult expected = outcome switch
        {
            "missing" => new ContactUserNotFound(userUuid, "Unknown user"),
            "duplicate" => new ContactAlreadyExists(userUuid, "Already exists"),
            "invalid" => new InvalidContact("Invalid contact"),
            _ => contactUuid
        };
        Contact? added = null;
        _contacts.Setup(r => r.AddContact(It.IsAny<Contact>(), cancellation.Token))
            .Callback<Contact, CancellationToken>((contact, _) => added = contact).ReturnsAsync(expected);

        var result = await _sut.AddContact(ownerUuid, userUuid, cancellation.Token);

        Assert.Equal(expected.Value, result.Value);
        Assert.NotNull(added);
        Assert.NotEqual(Guid.Empty, added.ContactUuid);
        Assert.Equal(ownerUuid, added.OwnerUuid);
        Assert.Equal(userUuid, added.UserUuid);
        _contacts.Verify(r => r.AddContact(It.IsAny<Contact>(), cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteContact_UsesOwnerAndReturnsDeletionOutcome(bool deleted)
    {
        var contactUuid = Guid.NewGuid();
        var ownerUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        _contacts.Setup(r => r.DeleteContact(contactUuid, ownerUuid, cancellation.Token)).ReturnsAsync(deleted);

        var result = await _sut.DeleteContact(contactUuid, ownerUuid, cancellation.Token);

        if (deleted)
            Assert.Equal(contactUuid, Assert.IsType<Guid>(result.Value));
        else
            Assert.Equal(contactUuid, Assert.IsType<ContactNotFound>(result.Value).ContactUuid);
        _contacts.Verify(r => r.DeleteContact(contactUuid, ownerUuid, cancellation.Token), Times.Once);
    }
}
