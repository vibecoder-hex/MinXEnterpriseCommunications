using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Infrastructure;
using Moq;
using Xunit;

namespace MinXTests.Infrastructure;

public class ChatHubTests
{
    [Fact]
    public async Task SendMessageToUser_UsesSenderClaimAndRoutesToRecipientUuid()
    {
        var recipient = new User
        {
            UserUuid = Guid.NewGuid(),
            Username = "recipient",
            PhoneNumber = "12345678",
            PasswordHash = "unused"
        };
        var users = new Mock<IUserQueryRepository>();
        users.Setup(repository => repository.GetUserByUsername(recipient.Username)).ReturnsAsync(recipient);

        var context = new Mock<HubCallerContext>();
        var senderUuid = Guid.NewGuid();
        context.SetupGet(caller => caller.UserIdentifier).Returns(senderUuid.ToString());
        context.SetupGet(caller => caller.User).Returns(new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "sender")], "Bearer")));

        var client = new Mock<IChatClient>();
        client.Setup(receiver => receiver.ReceiveMessage("sender", "hello")).Returns(Task.CompletedTask);
        var clients = new Mock<IHubCallerClients<IChatClient>>(MockBehavior.Strict);
        clients.Setup(callers => callers.User(recipient.UserUuid.ToString())).Returns(client.Object);

        var chats = new Mock<IChatCommandService>(MockBehavior.Strict);
        chats.Setup(service => service.GetOrCreatePrivateChat(senderUuid, recipient.UserUuid))
            .ReturnsAsync((ChatCommandResult)Guid.NewGuid());

        using var hub = new ChatHub(users.Object, chats.Object)
        {
            Context = context.Object,
            Clients = clients.Object
        };
        await hub.SendMessageToUser(recipient.Username, "hello");

        chats.Verify(service => service.GetOrCreatePrivateChat(senderUuid, recipient.UserUuid), Times.Once);
        client.Verify(receiver => receiver.ReceiveMessage("sender", "hello"), Times.Once);
    }
}
