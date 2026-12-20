using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class ChatCommandServiceTests
{
    private readonly Mock<IChatQueryRepository> _queries = new(MockBehavior.Strict);
    private readonly Mock<IChatCommandRepository> _commands = new(MockBehavior.Strict);
    private readonly Mock<IUserQueryRepository> _users = new(MockBehavior.Strict);
    private readonly ChatCommandService _sut;

    public ChatCommandServiceTests()
    {
        _sut = new ChatCommandService(_queries.Object, _commands.Object, _users.Object);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task GetOrCreatePrivateChat_InvalidUsers_DoesNotAccessRepositories(bool emptySender, bool emptyRecipient)
    {
        var userUuid = Guid.NewGuid();

        var result = await _sut.GetOrCreatePrivateChat(emptySender ? Guid.Empty : userUuid,
            emptyRecipient ? Guid.Empty : userUuid);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _queries.VerifyNoOtherCalls();
        _commands.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetOrCreatePrivateChat_LooksUpUnderLockAndCreatesOnlyWhenMissing(bool exists)
    {
        var senderUuid = Guid.NewGuid();
        var recipientUuid = Guid.NewGuid();
        var existing = new Chat { ChatUuid = Guid.NewGuid() };
        var insideLock = false;
        _commands.Setup(r => r.WithPrivateChatLock(senderUuid, recipientUuid, It.IsAny<Func<Task<Guid>>>()))
            .Returns<Guid, Guid, Func<Task<Guid>>>(async (_, _, action) =>
            {
                insideLock = true;
                try { return await action(); }
                finally { insideLock = false; }
            });
        _queries.Setup(r => r.GetChatByUserUuids(senderUuid, recipientUuid))
            .Callback(() => Assert.True(insideLock)).ReturnsAsync(exists ? existing : null);
        Chat? added = null;
        var sequence = new MockSequence();
        _commands.InSequence(sequence).Setup(r => r.AddChat(It.IsAny<Chat>()))
            .Callback<Chat>(chat => { Assert.True(insideLock); added = chat; }).Returns(Task.CompletedTask);
        _commands.InSequence(sequence).Setup(r => r.SaveChanges())
            .Callback(() => Assert.True(insideLock)).Returns(Task.CompletedTask);
        var started = DateTime.UtcNow;

        var result = await _sut.GetOrCreatePrivateChat(senderUuid, recipientUuid);

        var chatUuid = Assert.IsType<Guid>(result.Value);
        if (exists)
        {
            Assert.Equal(existing.ChatUuid, chatUuid);
            _commands.Verify(r => r.AddChat(It.IsAny<Chat>()), Times.Never);
            _commands.Verify(r => r.SaveChanges(), Times.Never);
        }
        else
        {
            Assert.NotNull(added);
            Assert.Equal(added.ChatUuid, chatUuid);
            Assert.NotEqual(Guid.Empty, chatUuid);
            Assert.Equal(ChatType.Private, added.Type);
            Assert.InRange(added.CreationTime, started, DateTime.UtcNow);
            Assert.Equal(new[] { senderUuid, recipientUuid }, added.ChatMembers.Select(m => m.UserUuid));
            Assert.Equal(2, added.ChatMembers.Select(m => m.ChatMemberUuid).Distinct().Count());
            Assert.All(added.ChatMembers, m =>
            {
                Assert.Equal(chatUuid, m.ChatUuid);
                Assert.NotEqual(Guid.Empty, m.ChatMemberUuid);
            });
            _commands.Verify(r => r.SaveChanges(), Times.Once);
        }
        _commands.Verify(r => r.WithPrivateChatLock(senderUuid, recipientUuid, It.IsAny<Func<Task<Guid>>>()), Times.Once);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    [InlineData(" Team ", "Team")]
    public async Task CreateGroupChat_DeduplicatesMembersAndNormalizesName(string? name, string? expectedName)
    {
        var creatorUuid = Guid.NewGuid();
        var memberUuid = Guid.NewGuid();
        _users.Setup(r => r.UsersExist(It.Is<Guid[]>(ids => ids.Length == 2 &&
            ids.Contains(creatorUuid) && ids.Contains(memberUuid)))).ReturnsAsync(true);
        Chat? added = null;
        var sequence = new MockSequence();
        _commands.InSequence(sequence).Setup(r => r.AddChat(It.IsAny<Chat>()))
            .Callback<Chat>(chat => added = chat).Returns(Task.CompletedTask);
        _commands.InSequence(sequence).Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);

        var result = await _sut.CreateGroupChat(creatorUuid, new[] { creatorUuid, memberUuid, memberUuid }, name);

        Assert.NotNull(added);
        Assert.Equal(added.ChatUuid, Assert.IsType<Guid>(result.Value));
        Assert.NotEqual(Guid.Empty, added.ChatUuid);
        Assert.Equal(ChatType.Public, added.Type);
        Assert.Equal(expectedName, added.Name);
        Assert.Equal(new[] { creatorUuid, memberUuid }, added.ChatMembers.Select(m => m.UserUuid));
        Assert.All(added.ChatMembers, m =>
        {
            Assert.Equal(added.ChatUuid, m.ChatUuid);
            Assert.NotEqual(Guid.Empty, m.ChatMemberUuid);
        });
        _commands.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Theory]
    [InlineData("creator-only")]
    [InlineData("empty-member")]
    [InlineData("empty-creator")]
    [InlineData("unknown-member")]
    public async Task CreateGroupChat_InvalidParticipants_DoesNotPersist(string scenario)
    {
        var creatorUuid = scenario == "empty-creator" ? Guid.Empty : Guid.NewGuid();
        var members = scenario switch
        {
            "creator-only" => new[] { creatorUuid },
            "empty-member" => new[] { Guid.Empty },
            _ => new[] { Guid.NewGuid() }
        };
        if (scenario == "unknown-member")
            _users.Setup(r => r.UsersExist(It.IsAny<Guid[]>())).ReturnsAsync(false);

        var result = await _sut.CreateGroupChat(creatorUuid, members);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _commands.VerifyNoOtherCalls();
        if (scenario != "unknown-member")
            _users.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OpenPrivateChat_UnknownRecipient_DoesNotCreateChat()
    {
        _users.Setup(r => r.GetUserByUsername("missing")).ReturnsAsync((User?)null);

        var result = await _sut.OpenPrivateChat(Guid.NewGuid(), "missing");

        Assert.Equal("missing", Assert.IsType<UserNotFound>(result.Value).Username);
        _commands.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OpenPrivateChat_Self_ReturnsInvalidParticipants()
    {
        var user = new User { UserUuid = Guid.NewGuid(), Username = "ivan" };
        _users.Setup(r => r.GetUserByUsername(user.Username)).ReturnsAsync(user);

        var result = await _sut.OpenPrivateChat(user.UserUuid, user.Username);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _commands.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OpenPrivateChat_ExistingChat_ReturnsRecipientDetails()
    {
        var senderUuid = Guid.NewGuid();
        var recipient = new User { UserUuid = Guid.NewGuid(), Username = "recipient" };
        var chatUuid = Guid.NewGuid();
        _users.Setup(r => r.GetUserByUsername(recipient.Username)).ReturnsAsync(recipient);
        _commands.Setup(r => r.WithPrivateChatLock(senderUuid, recipient.UserUuid, It.IsAny<Func<Task<Guid>>>()))
            .Returns<Guid, Guid, Func<Task<Guid>>>((_, _, action) => action());
        _queries.Setup(r => r.GetChatByUserUuids(senderUuid, recipient.UserUuid))
            .ReturnsAsync(new Chat { ChatUuid = chatUuid });

        var result = await _sut.OpenPrivateChat(senderUuid, recipient.Username);

        Assert.Equal(new PrivateChatDto(chatUuid, recipient.UserUuid, recipient.Username),
            Assert.IsType<PrivateChatDto>(result.Value));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteChat_ForwardsUserAndCancellationAndReturnsOutcome(bool deleted)
    {
        var chatUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        _commands.Setup(r => r.DeleteChat(chatUuid, userUuid, cancellation.Token)).ReturnsAsync(deleted);

        var result = await _sut.DeleteChat(chatUuid, userUuid, cancellation.Token);

        if (deleted)
            Assert.Equal(chatUuid, Assert.IsType<Guid>(result.Value));
        else
            Assert.Equal(chatUuid, Assert.IsType<ChatNotFound>(result.Value).ChatUuid);
    }
}
