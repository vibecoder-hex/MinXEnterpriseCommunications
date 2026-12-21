using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class ChatQueryServiceTests
{
    private readonly Mock<IChatQueryRepository> _chats = new(MockBehavior.Strict);
    private readonly Mock<IMessageQueryRepository> _messages = new(MockBehavior.Strict);
    private readonly ChatQueryService _sut;

    public ChatQueryServiceTests()
    {
        _sut = new ChatQueryService(_chats.Object, _messages.Object);
    }

    [Fact]
    public async Task GetPrivateChats_SortsByLastMessageOrCreationTimeDescending()
    {
        var userUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var time = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var old = new ChatDto(Guid.NewGuid(), "old", time, null);
        var active = new ChatDto(Guid.NewGuid(), "active", time,
            new MessageDto(Guid.NewGuid(), "hello", time.AddDays(2), false));
        var recent = new ChatDto(Guid.NewGuid(), "recent", time.AddDays(1), null);
        _chats.Setup(r => r.GetPrivateChats(userUuid, cancellation.Token))
            .ReturnsAsync(new List<ChatDto> { old, recent, active });

        var result = await _sut.GetPrivateChats(userUuid, cancellation.Token);

        Assert.Equal(new[] { active, recent, old }, result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IsChatMember_ReturnsRepositoryDecision(bool isMember)
    {
        var chatUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        _chats.Setup(r => r.IsChatMember(chatUuid, userUuid, cancellation.Token)).ReturnsAsync(isMember);

        Assert.Equal(isMember, await _sut.IsChatMember(chatUuid, userUuid, cancellation.Token));
    }

    [Fact]
    public async Task GetGroupChats_ReturnsGroupDetailsForUser()
    {
        var userUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var groups = new List<GroupChatDto>
        {
            new(Guid.NewGuid(), DateTime.UtcNow, new List<ChatMemberDto>(), "Team")
        };
        _chats.Setup(r => r.GetGroupChats(userUuid, cancellation.Token)).ReturnsAsync(groups);

        Assert.Equal(groups, await _sut.GetGroupChats(userUuid, cancellation.Token));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(50, false)]
    [InlineData(51, true)]
    public async Task GetMessages_ReturnsChronologicalPageAndLookaheadFlag(int count, bool hasMore)
    {
        var chatUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var time = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var messages = Enumerable.Range(0, count).Select(i => new Message
        {
            MessageUuid = Guid.NewGuid(), ChatUuid = chatUuid, Text = $"message {i}",
            SendingTime = time.AddMinutes(-i), SenderUuid = i % 2 == 0 ? userUuid : Guid.NewGuid(),
            SenderUu = i % 2 == 0 ? new User { Username = "ivan" } : null!
        }).ToList();
        _messages.Setup(r => r.GetMessagesByChatUuid(chatUuid, userUuid, 51, null, cancellation.Token))
            .ReturnsAsync(messages);

        var result = await _sut.GetMessages(chatUuid, userUuid, null, cancellation.Token);

        var page = Assert.IsType<MessagePageDto>(result.Value);
        Assert.Equal(hasMore, page.HasMore);
        var expected = messages.Take(50).Reverse().Select(m =>
            new MessageDto(m.MessageUuid, m.Text, m.SendingTime, m.SenderUuid == userUuid, m.SenderUu?.Username));
        Assert.Equal(expected, page.Messages);
        _messages.Verify(r => r.GetMessagesByChatUuid(chatUuid, userUuid, 51, null, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetMessages_MissingOrForeignCursor_DoesNotLoadHistory(bool foreignChat)
    {
        var chatUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        var messageUuid = Guid.NewGuid();
        _messages.Setup(r => r.GetMessageByUuid(messageUuid, userUuid))
            .ReturnsAsync(foreignChat ? new Message { MessageUuid = messageUuid, ChatUuid = Guid.NewGuid() } : null);

        var result = await _sut.GetMessages(chatUuid, userUuid, messageUuid, TestContext.Current.CancellationToken);

        Assert.IsType<InvalidMessageCursor>(result.Value);
        _messages.Verify(r => r.GetMessagesByChatUuid(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(),
            It.IsAny<(DateTime, Guid)?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetMessages_ValidCursor_ForwardsTimestampAndUuid()
    {
        var chatUuid = Guid.NewGuid();
        var userUuid = Guid.NewGuid();
        var cursor = new Message { MessageUuid = Guid.NewGuid(), ChatUuid = chatUuid, SendingTime = DateTime.UtcNow };
        using var cancellation = new CancellationTokenSource();
        _messages.Setup(r => r.GetMessageByUuid(cursor.MessageUuid, userUuid)).ReturnsAsync(cursor);
        _messages.Setup(r => r.GetMessagesByChatUuid(chatUuid, userUuid, 51,
            new ValueTuple<DateTime, Guid>(cursor.SendingTime, cursor.MessageUuid), cancellation.Token))
            .ReturnsAsync(new List<Message>());

        var result = await _sut.GetMessages(chatUuid, userUuid, cursor.MessageUuid, cancellation.Token);

        Assert.Empty(Assert.IsType<MessagePageDto>(result.Value).Messages);
        _messages.Verify(r => r.GetMessagesByChatUuid(chatUuid, userUuid, 51,
            new ValueTuple<DateTime, Guid>(cursor.SendingTime, cursor.MessageUuid), cancellation.Token), Times.Once);
    }
}
