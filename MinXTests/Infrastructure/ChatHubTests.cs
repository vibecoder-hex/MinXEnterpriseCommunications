using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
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
            .ReturnsAsync(Result<List<Guid>>.Failure("Not a member."));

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
        var pending = new TaskCompletionSource<Result<List<Guid>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _messages.Setup(service => service.SaveGroupMessage(_senderUuid, chatUuid, "hello", default))
            .Returns(pending.Task);
        var recipient = new Mock<IChatClient>(MockBehavior.Strict);
        var sender = new Mock<IChatClient>(MockBehavior.Strict);
        recipient.Setup(client => client.ReceiveGroupMessage(chatUuid, false)).Returns(Task.CompletedTask);
        sender.Setup(client => client.ReceiveGroupMessage(chatUuid, true)).Returns(Task.CompletedTask);
        _clients.Setup(clients => clients.Users(new[] { memberUuid.ToString() })).Returns(recipient.Object);
        _clients.Setup(clients => clients.User(_senderUuid.ToString())).Returns(sender.Object);

        using var hub = CreateHub();
        var sending = hub.SendMessageToGroup(chatUuid, "hello");
        _clients.VerifyNoOtherCalls();

        pending.SetResult(Result<List<Guid>>.Success([_senderUuid, memberUuid]));
        await sending;

        recipient.Verify(client => client.ReceiveGroupMessage(chatUuid, false), Times.Once);
        sender.Verify(client => client.ReceiveGroupMessage(chatUuid, true), Times.Once);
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
        var saved = (MessageUuid: Guid.NewGuid(), RecipientUuid: Guid.NewGuid());
        var pending = new TaskCompletionSource<Result<(Guid MessageUuid, Guid RecipientUuid)>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _messages.Setup(service => service.SavePrivateMessage(_senderUuid, "recipient", "hello"))
            .Returns(pending.Task);
        var client = new Mock<IChatClient>();
        client.Setup(receiver => receiver.ReceiveMessage("sender", "hello")).Returns(Task.CompletedTask);
        _clients.Setup(callers => callers.User(saved.RecipientUuid.ToString())).Returns(client.Object);

        using var hub = CreateHub();
        var sending = hub.SendMessageToUser("recipient", "hello");
        _clients.VerifyNoOtherCalls();

        pending.SetResult(Result<(Guid, Guid)>.Success(saved));
        await sending;

        client.Verify(receiver => receiver.ReceiveMessage("sender", "hello"), Times.Once);
    }

    [Fact]
    public async Task SendMessageToUser_UnknownRecipient_ReturnsErrorWithoutNotifyingClients()
    {
        _messages.Setup(service => service.SavePrivateMessage(_senderUuid, "recipient", "hello"))
            .ReturnsAsync(Result<(Guid, Guid)>.Failure("Recipient not found.", ErrorType.NotFound));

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
