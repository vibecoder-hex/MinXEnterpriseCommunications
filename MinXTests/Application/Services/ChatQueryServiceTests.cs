using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXTests.Application.Services;

public class ChatQueryServiceTests
{
    private readonly Guid _chatUuid = Guid.NewGuid();
    private readonly Guid _userUuid = Guid.NewGuid();
    private readonly Mock<IMessageQueryRepository> _messages = new(MockBehavior.Strict);
    private readonly ChatQueryService _sut;

    public ChatQueryServiceTests()
    {
        _sut = new ChatQueryService(Mock.Of<IChatQueryRepository>(), _messages.Object);
    }

    [Theory]
    [InlineData(50, false)]
    [InlineData(51, true)]
    public async Task GetMessages_ReturnsLatestPageInChronologicalOrder(int count, bool hasMore)
    {
        var now = DateTime.UtcNow;
        var messages = Enumerable.Range(0, count).Select(i => new Message
        {
            MessageUuid = Guid.NewGuid(),
            ChatUuid = _chatUuid,
            SenderUuid = i == 0 ? _userUuid : Guid.NewGuid(),
            Text = i.ToString(),
            SendingTime = now.AddSeconds(-i)
        }).ToList();
        _messages.Setup(r => r.GetMessagesByChatUuid(_chatUuid, _userUuid, 51, null, default))
            .ReturnsAsync(messages);

        var result = await _sut.GetMessages(_chatUuid, _userUuid, null);

        var page = Assert.IsType<MessagePageDto>(result.Value);
        Assert.Equal(hasMore, page.HasMore);
        Assert.Equal(50, page.Messages.Count);
        Assert.Equal(messages[49].MessageUuid, page.Messages[0].MessageUuid);
        Assert.False(page.Messages[0].IsMine);
        Assert.Equal(messages[0].MessageUuid, page.Messages[^1].MessageUuid);
        Assert.True(page.Messages[^1].IsMine);
    }

    [Fact]
    public async Task GetMessages_CursorFromAnotherChat_ReturnsInvalidCursor()
    {
        var cursor = new Message { MessageUuid = Guid.NewGuid(), ChatUuid = Guid.NewGuid() };
        _messages.Setup(r => r.GetMessageByUuid(cursor.MessageUuid, _userUuid)).ReturnsAsync(cursor);

        var result = await _sut.GetMessages(_chatUuid, _userUuid, cursor.MessageUuid);

        Assert.IsType<InvalidMessageCursor>(result.Value);
    }
}
