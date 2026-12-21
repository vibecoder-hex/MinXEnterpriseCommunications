using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXTests.Application.Services;

public class AuthenticationServiceTests
{
    private const string Username = "vibecoderhex";
    private const string Password = "P@ssw0rd!";
    private const string StoredHash = "stored-password-hash";
    private const string Token = "header.payload.signature";

    private readonly Mock<IUserQueryRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserCommandRepository> _userCommandRepository = new(MockBehavior.Strict);
    private readonly Mock<ITokenProvider> _tokenProvider = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher<User>> _passwordHasher = new(MockBehavior.Strict);
    private readonly AuthenticationService _sut;

    public AuthenticationServiceTests()
    {
        _sut = CreateSut(_passwordHasher.Object);
    }

    private AuthenticationService CreateSut(IPasswordHasher<User> passwordHasher)
        => new(_tokenProvider.Object, _userRepository.Object, _userCommandRepository.Object, passwordHasher);

    private static User CreateUser() => new()
    {
        UserUuid = Guid.NewGuid(),
        Username = Username,
        Email = "vibecoderhex@example.com",
        Role = UserRole.User,
        Status = UserStatus.Offline,
        PhoneNumber = "+10000000000",
        PasswordHash = StoredHash,
        RegisterDate = new DateOnly(2026, 1, 1)
    };

    [Fact]
    public async Task Login_UserDoesNotExist_ReturnsUserNotFound()
    {
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync((User?)null);

        var result = await _sut.Login(new LoginDto(Username, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Equal($"Unknown user {Username}", result.Error);

        // The password must not be checked (and no token issued) when the user is unknown.
        _passwordHasher.Verify(
            h => h.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_IncorrectPassword_ReturnsIncorrectPassword()
    {
        var user = CreateUser();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, StoredHash, Password))
            .Returns(PasswordVerificationResult.Failed);

        var result = await _sut.Login(new LoginDto(Username, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal("Invalid password", result.Error);

        // The failed attempt must not produce a token or touch the database.
        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenIssuedForUser()
    {
        var user = CreateUser();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, StoredHash, Password))
            .Returns(PasswordVerificationResult.Success);
        _tokenProvider
            .Setup(t => t.GetToken(user))
            .Returns(Token);

        var result = await _sut.Login(new LoginDto(Username, Password));

        Assert.True(result.IsSuccess);
        Assert.Equal(Token, result.Value);
        _userRepository.Verify(r => r.GetUserByUsername(Username), Times.Once);
        _passwordHasher.Verify(h => h.VerifyHashedPassword(user, StoredHash, Password), Times.Once);
        _tokenProvider.Verify(t => t.GetToken(user), Times.Once);

        // A regular successful login must not write anything.
        _userCommandRepository.Verify(r => r.GetUserForUpdate(It.IsAny<string>()), Times.Never);
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Never);
    }

    [Fact]
    public async Task Login_SuccessRehashNeeded_RehashesPasswordAndSaves()
    {
        // ASP.NET Core Identity asks for a rehash when the stored hash uses outdated parameters;
        // such a login is still successful, but the new hash must be persisted.
        var user = CreateUser();
        var trackedUser = CreateUser();
        const string newHash = "new-password-hash";
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, StoredHash, Password))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);
        _userCommandRepository
            .Setup(r => r.GetUserForUpdate(Username))
            .ReturnsAsync(trackedUser);
        _passwordHasher
            .Setup(h => h.HashPassword(trackedUser, Password))
            .Returns(newHash);
        _userCommandRepository
            .Setup(r => r.SaveChanges())
            .Returns(Task.CompletedTask);
        _tokenProvider
            .Setup(t => t.GetToken(user))
            .Returns(Token);

        var result = await _sut.Login(new LoginDto(Username, Password));

        Assert.True(result.IsSuccess);
        Assert.Equal(Token, result.Value);
        Assert.Equal(newHash, trackedUser.PasswordHash);
        _userCommandRepository.Verify(r => r.GetUserForUpdate(Username), Times.Once);
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Once);
        _tokenProvider.Verify(t => t.GetToken(user), Times.Once);
    }

    [Fact]
    public async Task Login_SuccessRehashNeeded_UserDeletedConcurrently_StillReturnsToken()
    {
        // The password is already verified; a user deleted between the lookup and the
        // rehash must not turn a valid login into an error.
        var user = CreateUser();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, StoredHash, Password))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);
        _userCommandRepository
            .Setup(r => r.GetUserForUpdate(Username))
            .ReturnsAsync((User?)null);
        _tokenProvider
            .Setup(t => t.GetToken(user))
            .Returns(Token);

        var result = await _sut.Login(new LoginDto(Username, Password));

        Assert.True(result.IsSuccess);
        Assert.Equal(Token, result.Value);
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Never);
        _passwordHasher.Verify(h => h.HashPassword(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Login_UnknownPasswordVerificationResult_TreatedAsFailure()
    {
        var user = CreateUser();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, StoredHash, Password))
            .Returns((PasswordVerificationResult)42);

        var result = await _sut.Login(new LoginDto(Username, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal("Invalid password", result.Error);
        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_EmptyPassword_ReturnsIncorrectPassword()
    {
        var user = CreateUser();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _passwordHasher
            .Setup(h => h.VerifyHashedPassword(user, StoredHash, string.Empty))
            .Returns(PasswordVerificationResult.Failed);

        var result = await _sut.Login(new LoginDto(Username, string.Empty));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal("Invalid password", result.Error);
        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  vibecoderhex  ")]
    [InlineData("VibeCoderHex")]
    [InlineData("user@example.com")]
    public async Task Login_PassesUsernameToRepositoryUnchanged(string username)
    {
        // The service does not trim or normalize the username; the lookup key is exactly
        // what the client sent. The strict mock fails if the service rewrites it.
        _userRepository
            .Setup(r => r.GetUserByUsername(username))
            .ReturnsAsync((User?)null);

        var result = await _sut.Login(new LoginDto(username, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Equal($"Unknown user {username}", result.Error);
        _userRepository.Verify(r => r.GetUserByUsername(username), Times.Once);
    }

    [Fact]
    public async Task Login_RepositoryThrows_ExceptionPropagates()
    {
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ThrowsAsync(new InvalidOperationException("database is down"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Login(new LoginDto(Username, Password)));

        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    // The tests below use the real PasswordHasher and document how corrupted input
    // or corrupted stored data is handled today.

    [Fact]
    public async Task Login_NullPassword_ThrowsArgumentNullException()
    {
        var (user, hasher) = CreateUserWithRealHash();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        var sut = CreateSut(hasher);

        // LoginDto.Password is non-nullable, but JSON without "password" produces null at runtime,
        // so the controller currently answers 500 instead of 400/401.
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sut.Login(new LoginDto(Username, null!)));

        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_CorruptedStoredHash_ThrowsFormatException()
    {
        var (user, hasher) = CreateUserWithRealHash();
        user.PasswordHash = "not-a-base64-hash";
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        var sut = CreateSut(hasher);

        await Assert.ThrowsAsync<FormatException>(
            () => sut.Login(new LoginDto(Username, Password)));

        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_EmptyStoredHash_ReturnsIncorrectPassword()
    {
        var (user, hasher) = CreateUserWithRealHash();
        user.PasswordHash = string.Empty;
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        var sut = CreateSut(hasher);

        var result = await sut.Login(new LoginDto(Username, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal("Invalid password", result.Error);
        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_ValidCredentials_WorksWithRealPasswordHasher()
    {
        var (user, hasher) = CreateUserWithRealHash();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _tokenProvider
            .Setup(t => t.GetToken(user))
            .Returns(Token);
        var sut = CreateSut(hasher);

        var result = await sut.Login(new LoginDto(Username, Password));

        Assert.True(result.IsSuccess);
        Assert.Equal(Token, result.Value);
    }

    [Fact]
    public async Task Login_SuccessRehashNeeded_WithRealHasher_PersistsHashWithCurrentParameters()
    {
        // A hash produced with weaker/older parameters is accepted and then replaced
        // with a hash that verifies as "Success" against the current defaults.
        var outdatedHasher = new PasswordHasher<User>(
            Options.Create(new PasswordHasherOptions { IterationCount = 1000 }));
        var user = CreateUser();
        user.PasswordHash = outdatedHasher.HashPassword(user, Password);

        var trackedUser = CreateUser();
        trackedUser.PasswordHash = user.PasswordHash;

        var currentHasher = new PasswordHasher<User>();
        _userRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(user);
        _userCommandRepository
            .Setup(r => r.GetUserForUpdate(Username))
            .ReturnsAsync(trackedUser);
        _userCommandRepository
            .Setup(r => r.SaveChanges())
            .Returns(Task.CompletedTask);
        _tokenProvider
            .Setup(t => t.GetToken(user))
            .Returns(Token);

        var result = await CreateSut(currentHasher).Login(new LoginDto(Username, Password));

        Assert.True(result.IsSuccess);
        Assert.Equal(Token, result.Value);
        Assert.NotEqual(user.PasswordHash, trackedUser.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            currentHasher.VerifyHashedPassword(trackedUser, trackedUser.PasswordHash, Password));
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Once);
    }

    private static (User User, IPasswordHasher<User> Hasher) CreateUserWithRealHash()
    {
        var user = CreateUser();
        var hasher = new PasswordHasher<User>();
        user.PasswordHash = hasher.HashPassword(user, Password);
        return (user, hasher);
    }
}
