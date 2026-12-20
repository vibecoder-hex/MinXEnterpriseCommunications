using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class ContactQueryServiceTests
{
    private readonly Mock<IContactQueryRepository> _contacts = new(MockBehavior.Strict);
    private readonly ContactQueryService _sut;

    public ContactQueryServiceTests()
    {
        _sut = new ContactQueryService(_contacts.Object);
    }

    [Fact]
    public async Task GetContactUserByUuid_UnknownUser_ReturnsRequestedUuid()
    {
        var userUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        _contacts.Setup(r => r.GetContactUserByUuid(userUuid, cancellation.Token))
            .ReturnsAsync((ContactUserDto?)null);

        var result = await _sut.GetContactUserByUuid(userUuid, cancellation.Token);

        Assert.Equal(userUuid, Assert.IsType<ContactUserNotFound>(result.Value).UserUuid);
        _contacts.Verify(r => r.GetContactUserByUuid(userUuid, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetContactUserByUuid_ExistingUser_ReturnsFullProfile()
    {
        var userUuid = Guid.NewGuid();
        var profile = new ContactUserDto("ivan", "ivan@example.test", UserRole.User,
            UserStatus.Online, "+70000000000", "/avatar.png");
        _contacts.Setup(r => r.GetContactUserByUuid(userUuid, TestContext.Current.CancellationToken)).ReturnsAsync(profile);

        var result = await _sut.GetContactUserByUuid(userUuid, TestContext.Current.CancellationToken);

        Assert.Equal(profile, Assert.IsType<ContactUserDto>(result.Value));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetContacts_ReturnsOwnersContactsAndForwardsCancellation(bool hasContacts)
    {
        var ownerUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var contacts = new List<ContactDto>();
        if (hasContacts)
            contacts.Add(new ContactDto(Guid.NewGuid(), Guid.NewGuid(),
                new ContactUserDto("ivan", null, UserRole.User, UserStatus.Offline, "+70000000000", null)));
        _contacts.Setup(r => r.GetContacts(ownerUuid, cancellation.Token)).ReturnsAsync(contacts);

        var result = await _sut.GetContacts(ownerUuid, cancellation.Token);

        Assert.Equal(contacts, result);
        _contacts.Verify(r => r.GetContacts(ownerUuid, cancellation.Token), Times.Once);
    }
}
