using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class UserManagementServiceTests
{
    private readonly Mock<IUserQueryRepository> _users = new(MockBehavior.Strict);
    private readonly UserManagementService _sut;

    public UserManagementServiceTests()
    {
        _sut = new UserManagementService(_users.Object);
    }

    [Theory]
    [InlineData(UserRole.User, "ivan@example.test", "/avatar.png")]
    [InlineData(UserRole.Admin, null, null)]
    public async Task GetProfile_ExistingUser_ReturnsCompleteProfile(
        UserRole role, string? email, string? mediaUrl)
    {
        var profile = new UserProfileDto("ivan", email, role, "+70000000000", mediaUrl);
        _users.Setup(x => x.GetUserProfileDataByUsername("ivan")).ReturnsAsync(profile);

        var result = await _sut.GetProfile("ivan");

        Assert.Equal(profile, Assert.IsType<UserProfileDto>(result.Value));
        _users.Verify(x => x.GetUserProfileDataByUsername("ivan"), Times.Once);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData(" ivan ")]
    [InlineData("Иван😀")]
    [InlineData("' OR 1=1 --")]
    [Trait("Category", "CurrentBehavior")]
    public async Task GetProfile_UsernameNotFoundByRepository_ReturnsOriginalUsernameInError(string? username)
    {
        // Input is forwarded as-is. This does not test database sanitization or input validation.
        _users.Setup(x => x.GetUserProfileDataByUsername(username!)).ReturnsAsync((UserProfileDto?)null);

        var result = await _sut.GetProfile(username!);

        var error = Assert.IsType<UserNotFound>(result.Value);
        Assert.Equal(username, error.Username);
        Assert.Equal("Unknown user", error.Error);
        _users.Verify(x => x.GetUserProfileDataByUsername(username!), Times.Once);
    }

    [Fact]
    public async Task GetProfile_RepositoryFails_PropagatesException()
    {
        var error = new InvalidOperationException("Repository unavailable");
        _users.Setup(x => x.GetUserProfileDataByUsername("ivan")).ThrowsAsync(error);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetProfile("ivan"));

        Assert.Same(error, actual);
    }

    [Fact]
    public async Task GetProfile_RepositoryHasNotCompleted_AwaitsProfile()
    {
        var profile = new UserProfileDto("ivan", null, UserRole.User, "+70000000000", null);
        var lookup = new TaskCompletionSource<UserProfileDto?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _users.Setup(x => x.GetUserProfileDataByUsername("ivan")).Returns(lookup.Task);

        var getProfile = _sut.GetProfile("ivan");

        Assert.False(getProfile.IsCompleted);
        lookup.SetResult(profile);
        var result = await getProfile.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(profile, Assert.IsType<UserProfileDto>(result.Value));
    }
}
