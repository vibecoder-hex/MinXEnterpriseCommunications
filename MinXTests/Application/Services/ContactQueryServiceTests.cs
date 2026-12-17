using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using Moq;

namespace MinXTests.Application.Services;

public class ContactQueryServiceTests
{
    private const string Username = "vibecoderhex";

    private readonly Mock<IContactQueryRepository> _contactQueryRepository = new(MockBehavior.Strict);
    private readonly ContactQueryService _sut;

    public ContactQueryServiceTests()
    {
        _sut = new ContactQueryService(_contactQueryRepository.Object);
    }

    [Fact]
    public async Task GetContactUserByUuid_UserDoesNotExist_ReturnsContactUserNotFound()
    {
        var userUuid = Guid.NewGuid();
        _contactQueryRepository
            .Setup(r => r.GetContactUserByUuid(userUuid, default))
            .ReturnsAsync((ContactUserDto?)null);

        var result = await _sut.GetContactUserByUuid(userUuid);

        var notFound = Assert.IsType<ContactUserNotFound>(result.Value);
        Assert.Equal(userUuid, notFound.UserUuid);
        Assert.Equal("Unknown user", notFound.Error);
    }

    [Fact]
    public async Task GetContactUserByUuid_UserExists_ReturnsContactUser()
    {
        var userUuid = Guid.NewGuid();
        var contactUser = new ContactUserDto(Username, null, UserRole.User, UserStatus.Online, "+10000000000", null);
        _contactQueryRepository
            .Setup(r => r.GetContactUserByUuid(userUuid, default))
            .ReturnsAsync(contactUser);

        var result = await _sut.GetContactUserByUuid(userUuid);

        Assert.Same(contactUser, Assert.IsType<ContactUserDto>(result.Value));
    }

    [Fact]
    public async Task GetContacts_NoContacts_ReturnsEmptyList()
    {
        var ownerUuid = Guid.NewGuid();
        _contactQueryRepository.Setup(r => r.GetContacts(ownerUuid, default)).ReturnsAsync(new List<ContactDto>());

        var contacts = await _sut.GetContacts(ownerUuid);

        Assert.Empty(contacts);
    }
}
