using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class AuthenticationServiceTests
{
    private readonly Mock<IUserQueryRepository> _users = new(MockBehavior.Strict);
    private readonly Mock<IUserCommandRepository> _userCommandRepository = new(MockBehavior.Strict);
    private readonly Mock<ITokenProvider> _tokens = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher<User>> _passwords = new(MockBehavior.Strict);
    private readonly AuthenticationService _sut;

    public AuthenticationServiceTests()
    {
        _sut = new AuthenticationService(_tokens.Object, _users.Object, _userCommandRepository.Object, _passwords.Object);
    }

    [Theory]
    [InlineData(PasswordVerificationResult.Success)]
    [InlineData(PasswordVerificationResult.SuccessRehashNeeded)]
    public async Task Login_ValidPassword_ReturnsTokenForFoundUser(
        PasswordVerificationResult verification)
    {
        // Arrange
        var user = CreateUser();
        _users.Setup(x => x.GetUserByUsername("ivan")).ReturnsAsync(user);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, "correct-password"))
            .Returns(verification);
        _tokens.Setup(x => x.GetToken(user)).Returns("issued-access-token");
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            _userCommandRepository.Setup(x => x.GetUserForUpdate("ivan")).ReturnsAsync((User?)null);

        // Act
        var result = await _sut.Login(new LoginDto("ivan", "correct-password"));

        // Assert
        Assert.Equal("issued-access-token", Assert.IsType<string>(result.Value));
        _users.Verify(x => x.GetUserByUsername("ivan"), Times.Once);
        _passwords.Verify(x => x.VerifyHashedPassword(user, user.PasswordHash, "correct-password"), Times.Once);
        _tokens.Verify(x => x.GetToken(user), Times.Once);
    }

    [Fact]
    public async Task Login_UnknownUser_ReturnsUserNotFoundWithoutVerifyingPasswordOrIssuingToken()
    {
        _users.Setup(x => x.GetUserByUsername("missing")).ReturnsAsync((User?)null);

        var result = await _sut.Login(new LoginDto("missing", "any-password"));

        Assert.Equal(new UserNotFound("missing", "Unknown user"), Assert.IsType<UserNotFound>(result.Value));
        _passwords.Verify(x => x.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Theory]
    [InlineData(PasswordVerificationResult.Failed)]
    [InlineData((PasswordVerificationResult)999)]
    public async Task Login_PasswordNotVerified_ReturnsIncorrectPasswordWithoutIssuingToken(
        PasswordVerificationResult verification)
    {
        var user = CreateUser();
        _users.Setup(x => x.GetUserByUsername("ivan")).ReturnsAsync(user);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, "wrong-password"))
            .Returns(verification);

        var result = await _sut.Login(new LoginDto("ivan", "wrong-password"));

        Assert.Equal(new IncorrectPassword("Invalid password"), Assert.IsType<IncorrectPassword>(result.Value));
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    // Characterization: no validation/normalization is implemented in the service.
    // A mock repository returning null does not prove that invalid usernames are rejected.
    [Theory]
    [Trait("Category", "CurrentBehavior")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData(" ivan ")]
    [InlineData("Иван😀")]
    [InlineData("' OR 1=1 --")]
    public async Task Login_UsernameNotFoundByRepository_ReturnsOriginalUsernameInError(string? username)
    {
        _users.Setup(x => x.GetUserByUsername(username!)).ReturnsAsync((User?)null);

        var result = await _sut.Login(new LoginDto(username!, "password"));

        var error = Assert.IsType<UserNotFound>(result.Value);
        Assert.Equal(username, error.Username);
        Assert.Equal("Unknown user", error.Error);
        _users.Verify(x => x.GetUserByUsername(username!), Times.Once);
        _passwords.Verify(x => x.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Theory]
    [Trait("Category", "CurrentBehavior")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData("Пароль😀")]
    [InlineData("' OR 1=1 --")]
    public async Task Login_PasswordRejectedByHasher_ReturnsIncorrectPassword(string? password)
    {
        var user = CreateUser();
        _users.Setup(x => x.GetUserByUsername("ivan")).ReturnsAsync(user);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, password!))
            .Returns(PasswordVerificationResult.Failed);

        var result = await _sut.Login(new LoginDto("ivan", password!));

        Assert.IsType<IncorrectPassword>(result.Value);
        _passwords.Verify(x => x.VerifyHashedPassword(user, user.PasswordHash, password!), Times.Once);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    [Trait("Category", "CurrentBehavior")]
    public async Task Login_EmptyCredentialsAcceptedByDependencies_ReturnsToken()
    {
        // Exposes the missing input validation; not a requirement to allow empty credentials.
        var user = CreateUser();
        _users.Setup(x => x.GetUserByUsername("")).ReturnsAsync(user);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, ""))
            .Returns(PasswordVerificationResult.Success);
        _tokens.Setup(x => x.GetToken(user)).Returns("token");

        var result = await _sut.Login(new LoginDto("", ""));

        Assert.Equal("token", Assert.IsType<string>(result.Value));
    }

    [Fact]
    [Trait("Category", "CurrentBehavior")]
    public async Task Login_NullDto_ThrowsNullReferenceExceptionBeforeCallingDependencies()
    {
        await Assert.ThrowsAsync<NullReferenceException>(() => _sut.Login(null!));

        _users.Verify(x => x.GetUserByUsername(It.IsAny<string>()), Times.Never);
        _passwords.Verify(x => x.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_RepositoryFails_PropagatesExceptionWithoutIssuingToken()
    {
        var error = new InvalidOperationException("Repository unavailable");
        _users.Setup(x => x.GetUserByUsername("ivan")).ThrowsAsync(error);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Login(new LoginDto("ivan", "password")));

        Assert.Same(error, actual);
        _passwords.Verify(x => x.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_PasswordHasherFails_PropagatesExceptionWithoutIssuingToken()
    {
        var user = CreateUser();
        var error = new FormatException("Malformed password hash");
        _users.Setup(x => x.GetUserByUsername("ivan")).ReturnsAsync(user);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, "password"))
            .Throws(error);

        var actual = await Assert.ThrowsAsync<FormatException>(
            () => _sut.Login(new LoginDto("ivan", "password")));

        Assert.Same(error, actual);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_TokenProviderFails_PropagatesException()
    {
        var user = CreateUser();
        var error = new InvalidOperationException("Token generation failed");
        _users.Setup(x => x.GetUserByUsername("ivan")).ReturnsAsync(user);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, "password"))
            .Returns(PasswordVerificationResult.Success);
        _tokens.Setup(x => x.GetToken(user)).Throws(error);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Login(new LoginDto("ivan", "password")));

        Assert.Same(error, actual);
    }

    [Fact]
    public async Task Login_RepositoryHasNotCompleted_DoesNotIssueTokenUntilUserIsAvailable()
    {
        var user = CreateUser();
        var lookup = new TaskCompletionSource<User?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _users.Setup(x => x.GetUserByUsername("ivan")).Returns(lookup.Task);
        _passwords.Setup(x => x.VerifyHashedPassword(user, user.PasswordHash, "password"))
            .Returns(PasswordVerificationResult.Success);
        _tokens.Setup(x => x.GetToken(user)).Returns("token");

        var login = _sut.Login(new LoginDto("ivan", "password"));

        Assert.False(login.IsCompleted);
        _tokens.Verify(x => x.GetToken(It.IsAny<User>()), Times.Never);
        lookup.SetResult(user);
        var result = await login.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal("token", Assert.IsType<string>(result.Value));
    }

    private static User CreateUser() => new()
    {
        UserUuid = Guid.Parse("8f589bf8-89d6-4dfb-bad2-95adb11dbe6a"),
        Username = "ivan",
        PasswordHash = "stored-hash-for-mocked-verifier",
        PhoneNumber = "+70000000000"
    };
}
