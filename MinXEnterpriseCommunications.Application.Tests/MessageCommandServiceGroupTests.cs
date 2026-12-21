using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Services;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;
using Moq;

namespace MinXEnterpriseCommunications.Application.Tests;

public class MessageCommandServiceGroupTests
{
    private readonly Guid _senderUuid = Guid.NewGuid();
    private readonly User _recipient = new() { UserUuid = Guid.NewGuid(), Username = "recipient" };
    private readonly Mock<IChatCommandService> _chats = new(MockBehavior.Strict);
    private readonly Mock<IMessageCommandRepository> _messages = new(MockBehavior.Strict);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n")]
    public async Task SaveGroupMessage_BlankText_DoesNotReadMembersOrWrite(string? text)
    {
        var members = new Mock<IChatQueryRepository>(MockBehavior.Strict);
        var sut = new MessageCommandService(_chats.Object, _messages.Object, members.Object);

        var result = await sut.SaveGroupMessage(_senderUuid, Guid.NewGuid(), text!, TestContext.Current.CancellationToken);

        Assert.IsType<InvalidMessage>(result.Value);
        members.VerifyNoOtherCalls();
        _messages.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveGroupMessage_NotMember_DoesNotSave()
    {
        var chatUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var members = new Mock<IChatQueryRepository>(MockBehavior.Strict);
        members.Setup(r => r.GetGroupMemberUuids(chatUuid, _senderUuid, cancellation.Token))
            .ReturnsAsync(new List<Guid>());
        var sut = new MessageCommandService(_chats.Object, _messages.Object, members.Object);

        var result = await sut.SaveGroupMessage(_senderUuid, chatUuid, "hello", cancellation.Token);

        Assert.IsType<InvalidChatParticipants>(result.Value);
        _messages.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SaveGroupMessage_WaitsForPersistenceAndPropagatesSaveFailure(bool saveFails)
    {
        var chatUuid = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var memberUuids = new List<Guid> { _senderUuid, _recipient.UserUuid };
        var members = new Mock<IChatQueryRepository>(MockBehavior.Strict);
        members.Setup(r => r.GetGroupMemberUuids(chatUuid, _senderUuid, cancellation.Token))
            .ReturnsAsync(memberUuids);
        var sut = new MessageCommandService(_chats.Object, _messages.Object, members.Object);
        Message? added = null;
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sequence = new MockSequence();
        _messages.InSequence(sequence).Setup(r => r.AddMessage(It.IsAny<Message>()))
            .Callback<Message>(message => added = message).Returns(Task.CompletedTask);
        _messages.InSequence(sequence).Setup(r => r.SaveChanges()).Returns(pending.Task);
        var started = DateTime.UtcNow;

        var saving = sut.SaveGroupMessage(_senderUuid, chatUuid, " hello ", cancellation.Token);

        Assert.False(saving.IsCompleted);
        if (saveFails)
        {
            var error = new InvalidOperationException("Save failed");
            pending.SetException(error);
            var actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => saving.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            Assert.Same(error, actual);
        }
        else
        {
            pending.SetResult();
            var result = await saving.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.Equal(memberUuids, Assert.IsType<SavedGroupMessage>(result.Value).MemberUuids);
        }
        Assert.NotNull(added);
        Assert.NotEqual(Guid.Empty, added.MessageUuid);
        Assert.Equal(_senderUuid, added.SenderUuid);
        Assert.Equal(chatUuid, added.ChatUuid);
        Assert.Equal(" hello ", added.Text);
        Assert.Equal(MessageStatus.Sent, added.Status);
        Assert.InRange(added.SendingTime, started, DateTime.UtcNow);
        _messages.Verify(r => r.SaveChanges(), Times.Once);
        _chats.VerifyNoOtherCalls();
    }
}
