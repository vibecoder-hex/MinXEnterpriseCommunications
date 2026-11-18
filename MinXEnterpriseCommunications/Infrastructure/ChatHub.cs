using Microsoft.AspNetCore.SignalR;

namespace MinXEnterpriseCommunications.Infrastructure;

public interface IChatClient
{
    Task ReceiveMessage(string senderId, string message);
}

public class ChatHub : Hub<IChatClient>
{
    public async Task RegisterUser(string username)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, username);
    }
    
    public async Task SendMessageToUser(string senderId, string targetUserId, string message)
    {
        await Clients.Group(targetUserId).ReceiveMessage(senderId, message);
    }
}