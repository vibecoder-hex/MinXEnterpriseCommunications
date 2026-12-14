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
    private readonly Mock<IHubCallerClients<IChatClient>> _clients = new(MockBehavior.Strict);

    private ChatHub CreateHub()
    {
        var context = new Mock<HubCallerContext>();
        context.SetupGet(caller => caller.UserIdentifier).Returns(_senderUuid.ToString());
        context.SetupGet(caller => caller.User).Returns(new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "sender")], "Bearer")));

        return new ChatHub(_messages.Object) { Context = context.Object, Clients = _clients.Object };
    }

    [Fact]
    public async Task SendMessageToUser_WaitsForSaveBeforeRoutingToRecipientUuid()
    {
        var saved = new SavedPrivateMessage(Guid.NewGuid(), Guid.NewGuid());
        var pending = new TaskCompletionSource<MessageCommandResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _messages.Setup(service => service.SavePrivateMessage(_senderUuid, "recipient", "hello"))
            .Returns(pending.Task);
        var client = new Mock<IChatClient>();
        client.Setup(receiver => receiver.ReceiveMessage("sender", "hello")).Returns(Task.CompletedTask);
        _clients.Setup(callers => callers.User(saved.RecipientUuid.ToString())).Returns(client.Object);

        using var hub = CreateHub();
        var sending = hub.SendMessageToUser("recipient", "hello");
        _clients.VerifyNoOtherCalls();

        pending.SetResult(saved);
        await sending;

        client.Verify(receiver => receiver.ReceiveMessage("sender", "hello"), Times.Once);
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
