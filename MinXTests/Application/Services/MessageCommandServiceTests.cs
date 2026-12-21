using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXTests.Application.Services;

public class MessageCommandServiceTests
{
    private readonly Guid _senderUuid = Guid.NewGuid();
    private readonly User _recipient = new() { UserUuid = Guid.NewGuid(), Username = "recipient" };
    private readonly Mock<IChatCommandService> _chats = new(MockBehavior.Strict);
    private readonly Mock<IMessageCommandRepository> _messages = new(MockBehavior.Strict);
    private readonly MessageCommandService _sut;

    public MessageCommandServiceTests()
    {
        _sut = new MessageCommandService(_chats.Object, _messages.Object, Mock.Of<IChatQueryRepository>());
    }

    [Fact]
    public async Task SavePrivateMessage_ValidMessage_PersistsSentMessageBeforeReturning()
    {
        var chatUuid = Guid.NewGuid();
        var chat = new PrivateChatDto(chatUuid, _recipient.UserUuid, _recipient.Username);
        _chats.Setup(s => s.OpenPrivateChat(_senderUuid, _recipient.Username))
            .ReturnsAsync(Result<PrivateChatDto>.Success(chat));

        Message? addedMessage = null;
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sequence = new MockSequence();
        _messages.InSequence(sequence).Setup(r => r.AddMessage(It.IsAny<Message>()))
            .Callback<Message>(message => addedMessage = message)
            .Returns(Task.CompletedTask);
        _messages.InSequence(sequence).Setup(r => r.SaveChanges()).Returns(pending.Task);

        var saving = _sut.SavePrivateMessage(_senderUuid, _recipient.Username, "hello");
        Assert.False(saving.IsCompleted);
        pending.SetResult();
        var result = await saving;

        Assert.True(result.IsSuccess);
        var saved = result.Value;
        Assert.NotNull(addedMessage);
        Assert.NotEqual(Guid.Empty, addedMessage.MessageUuid);
        Assert.Equal(addedMessage.MessageUuid, saved.MessageUuid);
        Assert.Equal(_recipient.UserUuid, saved.RecipientUuid);
        Assert.Equal(_senderUuid, addedMessage.SenderUuid);
        Assert.Equal(chatUuid, addedMessage.ChatUuid);
        Assert.Equal("hello", addedMessage.Text);
        Assert.Equal(MessageStatus.Sent, addedMessage.Status);
        Assert.Equal(DateTimeKind.Utc, addedMessage.SendingTime.Kind);
        _messages.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Theory]
    [InlineData(" ", "hello")]
    [InlineData("recipient", " ")]
    public async Task SavePrivateMessage_MissingInput_ReturnsInvalidMessage(string username, string text)
    {
        var result = await _sut.SavePrivateMessage(_senderUuid, username, text);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal("A recipient and message are required.", result.Error);
        _messages.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SavePrivateMessage_UnknownRecipient_ReturnsUserNotFound()
    {
        _chats.Setup(s => s.OpenPrivateChat(_senderUuid, _recipient.Username))
            .ReturnsAsync(Result<PrivateChatDto>.Failure("Recipient not found.", ErrorType.NotFound));

        var result = await _sut.SavePrivateMessage(_senderUuid, _recipient.Username, "hello");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Equal("Recipient not found.", result.Error);
        _messages.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SavePrivateMessage_InvalidParticipants_DoesNotSaveMessage()
    {
        const string error = "Invalid participants.";
        _chats.Setup(s => s.OpenPrivateChat(_senderUuid, _recipient.Username))
            .ReturnsAsync(Result<PrivateChatDto>.Failure(error));

        var result = await _sut.SavePrivateMessage(_senderUuid, _recipient.Username, "hello");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal(error, result.Error);
        _messages.VerifyNoOtherCalls();
    }
}
