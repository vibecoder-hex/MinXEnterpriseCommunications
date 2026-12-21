using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class UserCommandServiceTests
{
    private readonly Mock<IUserQueryRepository> _queries = new(MockBehavior.Strict);
    private readonly Mock<IUserCommandRepository> _commands = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher<User>> _hasher = new(MockBehavior.Strict);
    private readonly UserCommandService _sut;

    public UserCommandServiceTests()
    {
        _sut = new UserCommandService(_queries.Object, _commands.Object, _hasher.Object);
    }

    [Fact]
    public async Task AddUser_ExistingUsername_DoesNotHashOrWrite()
    {
        var dto = new AddUserDto("ivan", "password", "+70000000000");
        _queries.Setup(r => r.GetUserByUsername(dto.Username)).ReturnsAsync(new User { Username = dto.Username });

        var result = await _sut.AddUser(dto);

        Assert.Equal(dto.Username, Assert.IsType<IsExists>(result.Value).Username);
        _hasher.VerifyNoOtherCalls();
        _commands.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    public async Task AddUser_ShortPassword_DoesNotHashOrWrite(string password)
    {
        _queries.Setup(r => r.GetUserByUsername("ivan")).ReturnsAsync((User?)null);

        var result = await _sut.AddUser(new AddUserDto("ivan", password, "+70000000000"));

        Assert.IsType<IncorrectPassword>(result.Value);
        _hasher.VerifyNoOtherCalls();
        _commands.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ivan@example.test")]
    public async Task AddUser_ValidInput_PersistsHashedUserBeforeReturningProfile(string? email)
    {
        var dto = new AddUserDto("ivan", "12345678", "+70000000000", email);
        _queries.Setup(r => r.GetUserByUsername(dto.Username)).ReturnsAsync((User?)null);
        User? hashedUser = null;
        User? addedUser = null;
        _hasher.Setup(h => h.HashPassword(It.IsAny<User>(), dto.Password))
            .Callback<User, string>((user, _) => hashedUser = user).Returns("stored-hash");
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sequence = new MockSequence();
        _commands.InSequence(sequence).Setup(r => r.AddUser(It.IsAny<User>()))
            .Callback<User>(user => addedUser = user).Returns(Task.CompletedTask);
        _commands.InSequence(sequence).Setup(r => r.SaveChanges()).Returns(pending.Task);
        var firstDate = DateOnly.FromDateTime(DateTime.UtcNow);

        var adding = _sut.AddUser(dto);

        Assert.False(adding.IsCompleted);
        pending.SetResult();
        var result = await adding.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        var profile = Assert.IsType<UserProfileDto>(result.Value);
        Assert.NotNull(addedUser);
        Assert.Same(hashedUser, addedUser);
        Assert.NotEqual(Guid.Empty, addedUser.UserUuid);
        Assert.Equal("stored-hash", addedUser.PasswordHash);
        Assert.Equal(UserRole.User, addedUser.Role);
        Assert.Equal(UserStatus.Offline, addedUser.Status);
        Assert.InRange(addedUser.RegisterDate, firstDate, DateOnly.FromDateTime(DateTime.UtcNow));
        Assert.Equal(new UserProfileDto(dto.Username, string.IsNullOrEmpty(email) ? null : email,
            UserRole.User, dto.PhoneNumber, null), profile);
        Assert.Equal(profile.Username, addedUser.Username);
        Assert.Equal(profile.Email, addedUser.Email);
        Assert.Equal(profile.PhoneNumber, addedUser.PhoneNumber);
        _commands.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task AddUser_SaveFails_PropagatesFailure()
    {
        var error = new InvalidOperationException("Save failed");
        _queries.Setup(r => r.GetUserByUsername("ivan")).ReturnsAsync((User?)null);
        _hasher.Setup(h => h.HashPassword(It.IsAny<User>(), "password")).Returns("stored-hash");
        _commands.Setup(r => r.AddUser(It.IsAny<User>())).Returns(Task.CompletedTask);
        _commands.Setup(r => r.SaveChanges()).ThrowsAsync(error);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.AddUser(new AddUserDto("ivan", "password", "+70000000000")));

        Assert.Same(error, actual);
    }
}
