using Microsoft.AspNetCore.Identity;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXTests.Application.Services;

public class UserCommandServiceTests
{
    private const string Username = "vibecoderhex";
    private const string Password = "P@ssw0rd!";
    private const string PhoneNumber = "+10000000000";
    private const string Email = "vibecoderhex@example.com";
    private const string PasswordHash = "hashed-password";

    private readonly Mock<IUserQueryRepository> _userQueryRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserCommandRepository> _userCommandRepository = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher<User>> _passwordHasher = new(MockBehavior.Strict);
    private readonly UserCommandService _sut;

    public UserCommandServiceTests()
    {
        _sut = new UserCommandService(
            _userQueryRepository.Object,
            _userCommandRepository.Object,
            _passwordHasher.Object);
    }

    private static AddUserDto CreateDto() => new(Username, Password, PhoneNumber, Email);

    /// <summary>
    /// Unwraps the union result. <c>Assert.IsType&lt;T&gt;(result)</c> does not work here,
    /// because boxing the union boxes the wrapper, not the payload stored in <c>Value</c>.
    /// </summary>
    private static T AssertResultIs<T>(UserCommandResult result) where T : class
        => Assert.IsType<T>(result.Value);

    [Fact]
    public async Task AddUser_UserAlreadyExists_ReturnsIsExists()
    {
        _userQueryRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync(new User { Username = Username });

        var result = await _sut.AddUser(CreateDto());

        var isExists = AssertResultIs<IsExists>(result);
        Assert.Equal(Username, isExists.Username);
        Assert.Equal("User already exists", isExists.Error);

        // Nothing must be written when the username is taken.
        _userCommandRepository.Verify(r => r.AddUser(It.IsAny<User>()), Times.Never);
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Never);
        _passwordHasher.Verify(h => h.HashPassword(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AddUser_NewUser_HashesPasswordAndPersistsUser()
    {
        User? addedUser = null;
        _userQueryRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync((User?)null);
        _passwordHasher
            .Setup(h => h.HashPassword(It.IsAny<User>(), Password))
            .Returns(PasswordHash);
        _userCommandRepository
            .Setup(r => r.AddUser(It.IsAny<User>()))
            .Callback<User>(user => addedUser = user)
            .Returns(Task.CompletedTask);
        _userCommandRepository
            .Setup(r => r.SaveChanges())
            .Returns(Task.CompletedTask);

        var result = await _sut.AddUser(CreateDto());

        var profile = AssertResultIs<UserProfileDto>(result);
        Assert.Equal(Username, profile.Username);
        Assert.Equal(Email, profile.Email);
        Assert.Equal(PhoneNumber, profile.PhoneNumber);
        Assert.Equal(UserRole.User, profile.Role);

        Assert.NotNull(addedUser);
        Assert.NotEqual(Guid.Empty, addedUser.UserUuid);
        Assert.Equal(Username, addedUser.Username);
        Assert.Equal(Email, addedUser.Email);
        Assert.Equal(PhoneNumber, addedUser.PhoneNumber);
        Assert.Equal(UserRole.User, addedUser.Role);
        Assert.Equal(UserStatus.Offline, addedUser.Status);
        Assert.Equal(PasswordHash, addedUser.PasswordHash);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), addedUser.RegisterDate);

        _userCommandRepository.Verify(r => r.AddUser(addedUser), Times.Once);
        _userCommandRepository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task AddUser_NewUser_StoresHashThatVerifiesWithRealHasher()
    {
        var hasher = new PasswordHasher<User>();
        var sut = new UserCommandService(
            _userQueryRepository.Object,
            _userCommandRepository.Object,
            hasher);

        User? addedUser = null;
        _userQueryRepository
            .Setup(r => r.GetUserByUsername(Username))
            .ReturnsAsync((User?)null);
        _userCommandRepository
            .Setup(r => r.AddUser(It.IsAny<User>()))
            .Callback<User>(user => addedUser = user)
            .Returns(Task.CompletedTask);
        _userCommandRepository
            .Setup(r => r.SaveChanges())
            .Returns(Task.CompletedTask);

        await sut.AddUser(CreateDto());

        Assert.NotNull(addedUser);
        Assert.NotEqual(Password, addedUser.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(addedUser, addedUser.PasswordHash, Password));
    }
}
