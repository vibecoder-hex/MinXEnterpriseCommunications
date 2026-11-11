using Microsoft.AspNetCore.SignalR;

namespace MinXEnterpriseCommunications.Infrastructure;

public interface IChatClient
{
    Task ReceiveMessage(string user, string message);
}

public class ChatHub : Hub<IChatClient>
{
    public async Task SendMessageToAll(string user, string message)
    {
        await Clients.All.ReceiveMessage(user, message);
    }
}