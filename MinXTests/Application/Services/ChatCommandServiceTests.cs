using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXTests.Application.Services;

public class ChatCommandServiceTests
{
    private static readonly Guid SenderUuid = Guid.Parse("683ada6d-18a7-42ed-872a-83775e84105b");
    private static readonly Guid RecipientUuid = Guid.Parse("adaba563-817a-404d-9bbb-fe64b988c27e");

    private readonly Mock<IChatQueryRepository> _chatQueryRepository = new(MockBehavior.Strict);
    private readonly Mock<IChatCommandRepository> _chatCommandRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserQueryRepository> _users = new(MockBehavior.Strict);
    private readonly ChatCommandService _sut;
    private bool _privateChatLockHeld;

    public ChatCommandServiceTests()
    {
        _sut = new ChatCommandService(_chatQueryRepository.Object, _chatCommandRepository.Object,
            _users.Object);
    }

    [Fact]
    public async Task CreateGroupChat_SavesCreatorAndDistinctMembersTogether()
    {
        var thirdUuid = Guid.NewGuid();
        _users.Setup(r => r.UsersExist(new[] { SenderUuid, RecipientUuid, thirdUuid })).ReturnsAsync(true);
        Chat? saved = null;
        _chatCommandRepository.Setup(r => r.AddChat(It.IsAny<Chat>()))
            .Callback<Chat>(chat => saved = chat).Returns(Task.CompletedTask);
        _chatCommandRepository.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);

        var result = await _sut.CreateGroupChat(SenderUuid, [RecipientUuid, SenderUuid, thirdUuid, RecipientUuid],
            "  Команда  ");

        var chatUuid = Assert.IsType<Guid>(result.Value);
        Assert.NotNull(saved);
        Assert.Equal(chatUuid, saved.ChatUuid);
        Assert.Equal(ChatType.Public, saved.Type);
        Assert.Equal("Команда", saved.Name);
        Assert.Equal(new[] { SenderUuid, RecipientUuid, thirdUuid }, saved.ChatMembers.Select(m => m.UserUuid));
        Assert.All(saved.ChatMembers, member => Assert.Equal(chatUuid, member.ChatUuid));
        _chatCommandRepository.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task CreateGroupChat_UnknownUser_DoesNotSaveGroup()
    {
        _users.Setup(r => r.UsersExist(new[] { SenderUuid, RecipientUuid })).ReturnsAsync(false);

        var result = await _sut.CreateGroupChat(SenderUuid, [RecipientUuid]);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _chatCommandRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateGroupChat_OnlyCreator_DoesNotSaveGroup()
    {
        var result = await _sut.CreateGroupChat(SenderUuid, [SenderUuid]);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _chatCommandRepository.VerifyNoOtherCalls();
    }

    public static TheoryData<Guid, Guid> InvalidParticipants => new()
    {
        { Guid.Empty, RecipientUuid },
        { SenderUuid, Guid.Empty },
        { SenderUuid, SenderUuid }
    };

    private void SetupPrivateChatLock()
    {
        // Mark only the callback as protected. This verifies the service's lock scope,
        // not PostgreSQL's behavior when two transactions compete for the same key.
        _chatCommandRepository
            .Setup(r => r.WithPrivateChatLock(SenderUuid, RecipientUuid, It.IsAny<Func<Task<Guid>>>()))
            .Returns(async (Guid _, Guid _, Func<Task<Guid>> action) =>
            {
                _privateChatLockHeld = true;
                try
                {
                    return await action();
                }
                finally
                {
                    _privateChatLockHeld = false;
                }
            });
    }

    [Theory]
    [MemberData(nameof(InvalidParticipants))]
    public async Task GetOrCreatePrivateChat_InvalidParticipants_ReturnsInvalidChatParticipants(
        Guid senderUuid, Guid recipientUuid)
    {
        var result = await _sut.GetOrCreatePrivateChat(senderUuid, recipientUuid);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _chatQueryRepository.VerifyNoOtherCalls();
        _chatCommandRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetOrCreatePrivateChat_ChatAlreadyExists_ReturnsExistingChatUuidWithoutWriting()
    {
        var existingChat = new Chat { ChatUuid = Guid.NewGuid(), Type = ChatType.Private };
        SetupPrivateChatLock();
        _chatQueryRepository
            .Setup(r => r.GetChatByUserUuids(SenderUuid, RecipientUuid))
            .Callback(() => Assert.True(_privateChatLockHeld))
            .ReturnsAsync(existingChat);

        var result = await _sut.GetOrCreatePrivateChat(SenderUuid, RecipientUuid);

        Assert.Equal(existingChat.ChatUuid, Assert.IsType<Guid>(result.Value));
        _chatCommandRepository.Verify(
            r => r.WithPrivateChatLock(SenderUuid, RecipientUuid, It.IsAny<Func<Task<Guid>>>()), Times.Once);
        // The lock wrapper is the only command repository call when a chat already exists.
        _chatCommandRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetOrCreatePrivateChat_ChatDoesNotExist_PersistsPrivateChatAndBothMembersInsideLock()
    {
        Chat? addedChat = null;
        // The missing-chat lookup must precede adding the chat and saving its members.
        var sequence = new MockSequence();
        SetupPrivateChatLock();
        _chatQueryRepository.InSequence(sequence)
            .Setup(r => r.GetChatByUserUuids(SenderUuid, RecipientUuid))
            .Callback(() => Assert.True(_privateChatLockHeld))
            .ReturnsAsync((Chat?)null);
        _chatCommandRepository.InSequence(sequence)
            .Setup(r => r.AddChat(It.IsAny<Chat>()))
            .Callback<Chat>(chat =>
            {
                Assert.True(_privateChatLockHeld);
                addedChat = chat;
            })
            .Returns(Task.CompletedTask);
        _chatCommandRepository.InSequence(sequence)
            .Setup(r => r.SaveChanges())
            .Callback(() => Assert.True(_privateChatLockHeld))
            .Returns(Task.CompletedTask);

        var result = await _sut.GetOrCreatePrivateChat(SenderUuid, RecipientUuid);

        Assert.NotNull(addedChat);
        Assert.NotEqual(Guid.Empty, addedChat.ChatUuid);
        Assert.Equal(addedChat.ChatUuid, Assert.IsType<Guid>(result.Value));
        Assert.Equal(ChatType.Private, addedChat.Type);
        Assert.Equal(DateTimeKind.Utc, addedChat.CreationTime.Kind);
        Assert.Equal(2, addedChat.ChatMembers.Count);
        var sender = Assert.Single(addedChat.ChatMembers, member => member.UserUuid == SenderUuid);
        var recipient = Assert.Single(addedChat.ChatMembers, member => member.UserUuid == RecipientUuid);
        Assert.NotEqual(sender.ChatMemberUuid, recipient.ChatMemberUuid);
        Assert.All(addedChat.ChatMembers, member =>
        {
            Assert.NotEqual(Guid.Empty, member.ChatMemberUuid);
            Assert.Equal(addedChat.ChatUuid, member.ChatUuid);
        });
        _chatCommandRepository.Verify(r => r.AddChat(addedChat), Times.Once);
        _chatCommandRepository.Verify(r => r.SaveChanges(), Times.Once);
    }
}
