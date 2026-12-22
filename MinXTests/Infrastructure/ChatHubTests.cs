using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Infrastructure;
using Moq;
using Xunit;

namespace MinXTests.Infrastructure;

public class ChatHubTests
{
    private readonly Guid _senderUuid = Guid.NewGuid();
    private readonly Mock<IMessageCommandService> _messages = new(MockBehavior.Strict);
    private readonly Mock<IChatQueryService> _chats = new(MockBehavior.Strict);
    private readonly Mock<IGroupManager> _groups = new(MockBehavior.Strict);
    private readonly Mock<IHubCallerClients<IChatClient>> _clients = new(MockBehavior.Strict);

    private ChatHub CreateHub()
    {
        var context = new Mock<HubCallerContext>();
        context.SetupGet(caller => caller.ConnectionId).Returns("connection");
        context.SetupGet(caller => caller.UserIdentifier).Returns(_senderUuid.ToString());
        context.SetupGet(caller => caller.User).Returns(new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "sender")], "Bearer")));

        return new ChatHub(_messages.Object, _chats.Object)
        {
            Context = context.Object,
            Clients = _clients.Object,
            Groups = _groups.Object
        };
    }

    [Fact]
    public async Task SendMessageToGroup_NotGroupMember_DoesNotNotifyClients()
    {
        var chatUuid = Guid.NewGuid();
        _messages.Setup(service => service.SaveGroupMessage(_senderUuid, chatUuid, "hello", default))
            .ReturnsAsync(Result<SavedMessageDto>.Failure("Not a member."));

        using var hub = CreateHub();
        var exception = await Assert.ThrowsAsync<HubException>(() => hub.SendMessageToGroup(chatUuid, "hello"));

        Assert.Equal("Not a member.", exception.Message);
        _clients.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SendMessageToGroup_WaitsForSaveAndNotifiesMembers()
    {
        var chatUuid = Guid.NewGuid();
        var memberUuid = Guid.NewGuid();
        var message = new MessageDto(Guid.NewGuid(), "hello", DateTime.UtcNow, true);
        var received = message with { IsMine = false, SenderUsername = "sender" };
        var pending = new TaskCompletionSource<Result<SavedMessageDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _messages.Setup(service => service.SaveGroupMessage(_senderUuid, chatUuid, "hello", default))
            .Returns(pending.Task);
        var recipient = new Mock<IChatClient>(MockBehavior.Strict);
        var sender = new Mock<IChatClient>(MockBehavior.Strict);
        recipient.Setup(client => client.ReceiveMessage(chatUuid, received)).Returns(Task.CompletedTask);
        sender.Setup(client => client.ReceiveMessage(chatUuid, message)).Returns(Task.CompletedTask);
        _clients.Setup(clients => clients.Users(new[] { memberUuid.ToString() })).Returns(recipient.Object);
        _clients.Setup(clients => clients.User(_senderUuid.ToString())).Returns(sender.Object);

        using var hub = CreateHub();
        var sending = hub.SendMessageToGroup(chatUuid, "hello");
        _clients.VerifyNoOtherCalls();

        pending.SetResult(Result<SavedMessageDto>.Success(new SavedMessageDto(chatUuid, message, [_senderUuid, memberUuid])));
        await sending;

        recipient.Verify(client => client.ReceiveMessage(chatUuid, received), Times.Once);
        sender.Verify(client => client.ReceiveMessage(chatUuid, message), Times.Once);
    }

    [Fact]
    public async Task JoinGroup_ChatMember_AddsCurrentConnection()
    {
        var chatUuid = Guid.NewGuid();
        _chats.Setup(service => service.IsChatMember(chatUuid, _senderUuid, default)).ReturnsAsync(true);
        _groups.Setup(groups => groups.AddToGroupAsync("connection", chatUuid.ToString(), default))
            .Returns(Task.CompletedTask);

        using var hub = CreateHub();
        await hub.JoinGroup(chatUuid);

        _groups.Verify(groups => groups.AddToGroupAsync("connection", chatUuid.ToString(), default), Times.Once);
    }

    [Fact]
    public async Task JoinGroup_NotChatMember_DoesNotAddConnection()
    {
        var chatUuid = Guid.NewGuid();
        _chats.Setup(service => service.IsChatMember(chatUuid, _senderUuid, default)).ReturnsAsync(false);

        using var hub = CreateHub();
        await Assert.ThrowsAsync<HubException>(() => hub.JoinGroup(chatUuid));

        _groups.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LeaveGroup_RemovesCurrentConnection()
    {
        var chatUuid = Guid.NewGuid();
        _groups.Setup(groups => groups.RemoveFromGroupAsync("connection", chatUuid.ToString(), default))
            .Returns(Task.CompletedTask);

        using var hub = CreateHub();
        await hub.LeaveGroup(chatUuid);

        _groups.Verify(groups => groups.RemoveFromGroupAsync("connection", chatUuid.ToString(), default), Times.Once);
    }

    [Fact]
    public async Task SendMessageToUser_WaitsForSaveBeforeRoutingToRecipientUuid()
    {
        var recipientUuid = Guid.NewGuid();
        var message = new MessageDto(Guid.NewGuid(), "hello", DateTime.UtcNow, true);
        var received = message with { IsMine = false, SenderUsername = "sender" };
        var saved = new SavedMessageDto(Guid.NewGuid(), message, [recipientUuid]);
        var pending = new TaskCompletionSource<Result<SavedMessageDto>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _messages.Setup(service => service.SavePrivateMessage(_senderUuid, "recipient", "hello"))
            .Returns(pending.Task);
        var sender = new Mock<IChatClient>(MockBehavior.Strict);
        sender.Setup(receiver => receiver.ReceiveMessage(saved.ChatUuid, message)).Returns(Task.CompletedTask);
        _clients.Setup(callers => callers.User(_senderUuid.ToString())).Returns(sender.Object);
        var client = new Mock<IChatClient>(MockBehavior.Strict);
        client.Setup(receiver => receiver.ReceiveMessage(saved.ChatUuid, received)).Returns(Task.CompletedTask);
        _clients.Setup(callers => callers.Users(new[] { recipientUuid.ToString() })).Returns(client.Object);

        using var hub = CreateHub();
        var sending = hub.SendMessageToUser("recipient", "hello");
        _clients.VerifyNoOtherCalls();

        pending.SetResult(Result<SavedMessageDto>.Success(saved));
        await sending;

        sender.Verify(receiver => receiver.ReceiveMessage(saved.ChatUuid, message), Times.Once);
        client.Verify(receiver => receiver.ReceiveMessage(saved.ChatUuid, received), Times.Once);
    }

    [Fact]
    public async Task SendMessageToUser_UnknownRecipient_ReturnsErrorWithoutNotifyingClients()
    {
        _messages.Setup(service => service.SavePrivateMessage(_senderUuid, "recipient", "hello"))
            .ReturnsAsync(Result<SavedMessageDto>.Failure("Recipient not found.", ErrorType.NotFound));

        using var hub = CreateHub();
        var exception = await Assert.ThrowsAsync<HubException>(() => hub.SendMessageToUser("recipient", "hello"));

        Assert.Equal("Recipient not found.", exception.Message);
        _clients.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SendMessageToUser_SaveFails_DoesNotNotifyRecipient()
    {
        _messages.Setup(service => service.SavePrivateMessage(_senderUuid, "recipient", "hello"))
            .ThrowsAsync(new InvalidOperationException("Save failed."));

        using var hub = CreateHub();
        await Assert.ThrowsAsync<InvalidOperationException>(() => hub.SendMessageToUser("recipient", "hello"));

        _clients.VerifyNoOtherCalls();
    }
}
