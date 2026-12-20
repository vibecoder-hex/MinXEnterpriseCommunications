using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class AuthenticationServicePersistenceTests
{
    private const string Username = "test-user";
    private readonly string _password = Guid.NewGuid().ToString();
    private const string StoredHash = "stored-password-hash";
    private const string Token = "header.payload.signature";

    private readonly Mock<IUserQueryRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserCommandRepository> _userCommandRepository = new(MockBehavior.Strict);
    private readonly Mock<ITokenProvider> _tokenProvider = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher<User>> _passwordHasher = new(MockBehavior.Strict);
    private readonly AuthenticationService _sut;

    public AuthenticationServicePersistenceTests()
    {
        _sut = CreateSut(_passwordHasher.Object);
    }

    private AuthenticationService CreateSut(IPasswordHasher<User> passwordHasher)
        => new(_tokenProvider.Object, _userRepository.Object, _userCommandRepository.Object, passwordHasher);

    private static User CreateUser() => new()
    {
        UserUuid = Guid.NewGuid(),
        Username = Username,
        PasswordHash = StoredHash
    };

    [Fact]
    public async Task Login_RehashSaveFails_DoesNotIssueToken()
    {
        var user = CreateUser();
        var trackedUser = CreateUser();
        var error = new InvalidOperationException("Save failed");
        _userRepository.Setup(r => r.GetUserByUsername(Username)).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.VerifyHashedPassword(user, StoredHash, _password))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);
        _userCommandRepository.Setup(r => r.GetUserForUpdate(Username)).ReturnsAsync(trackedUser);
        _passwordHasher.Setup(h => h.HashPassword(trackedUser, _password)).Returns("new-hash");
        _userCommandRepository.Setup(r => r.SaveChanges()).ThrowsAsync(error);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Login(new LoginDto(Username, _password)));

        Assert.Same(error, actual);
        _tokenProvider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Login_RehashPending_WaitsForPersistenceBeforeIssuingToken()
    {
        var user = CreateUser();
        var trackedUser = CreateUser();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _userRepository.Setup(r => r.GetUserByUsername(Username)).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.VerifyHashedPassword(user, StoredHash, _password))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);
        _userCommandRepository.Setup(r => r.GetUserForUpdate(Username)).ReturnsAsync(trackedUser);
        _passwordHasher.Setup(h => h.HashPassword(trackedUser, _password)).Returns("new-hash");
        _userCommandRepository.Setup(r => r.SaveChanges()).Returns(pending.Task);
        _tokenProvider.Setup(t => t.GetToken(user)).Returns(Token);

        var login = _sut.Login(new LoginDto(Username, _password));

        Assert.False(login.IsCompleted);
        _tokenProvider.Verify(t => t.GetToken(It.IsAny<User>()), Times.Never);
        pending.SetResult();
        var result = await login.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(Token, Assert.IsType<string>(result.Value));
        Assert.Equal(StoredHash, user.PasswordHash);
        Assert.Equal("new-hash", trackedUser.PasswordHash);
        _tokenProvider.Verify(t => t.GetToken(user), Times.Once);
    }

}
