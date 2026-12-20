using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class UserQueryServiceSearchTests
{
    private readonly Mock<IUserQueryRepository> _users = new(MockBehavior.Strict);
    private readonly UserQueryService _sut;

    public UserQueryServiceSearchTests()
    {
        _sut = new UserQueryService(_users.Object);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n")]
    public async Task SearchUsersByUsername_BlankQuery_DoesNotReadRepository(string? username)
    {
        var result = await _sut.SearchUsersByUsername(username!, TestContext.Current.CancellationToken);

        Assert.IsType<InvalidUserSearch>(result.Value);
        _users.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SearchUsersByUsername_Matches_ReturnsPublicFieldsInRepositoryOrder()
    {
        using var cancellation = new CancellationTokenSource();
        var users = new List<User>
        {
            new() { UserUuid = Guid.NewGuid(), Username = "ivan", MediaUrl = "/avatar.png", PasswordHash = "private" },
            new() { UserUuid = Guid.NewGuid(), Username = "ivan2", MediaUrl = null }
        };
        _users.Setup(r => r.SearchUsersByUsername("ivan", cancellation.Token)).ReturnsAsync(users);

        var result = await _sut.SearchUsersByUsername("ivan", cancellation.Token);

        var items = Assert.IsType<List<UserSearchItemDto>>(result.Value);
        Assert.Equal(users.Select(u => new UserSearchItemDto(u.UserUuid, u.Username, u.MediaUrl)), items);
        _users.Verify(r => r.SearchUsersByUsername("ivan", cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task SearchUsersByUsername_NoMatches_ReturnsEmptyList()
    {
        _users.Setup(r => r.SearchUsersByUsername("missing", TestContext.Current.CancellationToken)).ReturnsAsync(new List<User>());

        var result = await _sut.SearchUsersByUsername("missing", TestContext.Current.CancellationToken);

        Assert.Empty(Assert.IsType<List<UserSearchItemDto>>(result.Value));
    }

    [Fact]
    public async Task SearchUsersByUsername_RepositoryCancelled_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _users.Setup(r => r.SearchUsersByUsername("ivan", cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        var error = await Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.SearchUsersByUsername("ivan", cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
    }
}
