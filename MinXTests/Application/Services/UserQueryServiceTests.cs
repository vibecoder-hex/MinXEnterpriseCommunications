using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using Moq;

namespace MinXTests.Application.Services;

public class UserQueryServiceTests
{
    private const string Username = "vibecoderhex";

    private readonly Mock<IUserQueryRepository> _userQueryRepository = new(MockBehavior.Strict);
    private readonly UserQueryService _sut;

    public UserQueryServiceTests()
    {
        _sut = new UserQueryService(_userQueryRepository.Object);
    }

    /// <summary>
    /// Unwraps the union result. <c>Assert.IsType&lt;T&gt;(result)</c> does not work here,
    /// because boxing the union boxes the wrapper, not the payload stored in <c>Value</c>.
    /// </summary>
    private static T AssertResultIs<T>(UserQueryResult result) where T : class
        => Assert.IsType<T>(result.Value);

    [Fact]
    public async Task GetProfile_UserDoesNotExist_ReturnsUserNotFound()
    {
        _userQueryRepository
            .Setup(r => r.GetUserProfileDataByUsername(Username))
            .ReturnsAsync((UserProfileDto?)null);

        var result = await _sut.GetProfile(Username);

        var notFound = AssertResultIs<UserNotFound>(result);
        Assert.Equal(Username, notFound.Username);
        Assert.Equal("Unknown user", notFound.Error);
    }

    [Fact]
    public async Task GetProfile_UserExists_ReturnsProfile()
    {
        var profile = new UserProfileDto(Username, "vibecoderhex@example.com", UserRole.User, "+10000000000", null);
        _userQueryRepository
            .Setup(r => r.GetUserProfileDataByUsername(Username))
            .ReturnsAsync(profile);

        var result = await _sut.GetProfile(Username);

        Assert.Same(profile, AssertResultIs<UserProfileDto>(result));
        _userQueryRepository.Verify(r => r.GetUserProfileDataByUsername(Username), Times.Once);
    }
}
