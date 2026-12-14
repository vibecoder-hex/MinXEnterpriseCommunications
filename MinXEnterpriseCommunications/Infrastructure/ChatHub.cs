using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Infrastructure;

public interface IChatClient
{
    Task ReceiveMessage(string senderUsername, string message);
}

[Authorize]
public class ChatHub : Hub<IChatClient>
{
    private readonly IMessageCommandService _messageCommandService;

    public ChatHub(IMessageCommandService messageCommandService)
    {
        _messageCommandService = messageCommandService;
    }

    public async Task SendMessageToUser(string targetUsername, string message)
    {
        string? senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;
        if (!Guid.TryParse(Context.UserIdentifier, out var senderUuid) || string.IsNullOrEmpty(senderUsername))
            throw new HubException("The authenticated user is missing identity claims.");

        var result = await _messageCommandService.SavePrivateMessage(senderUuid, targetUsername, message);
        var recipientUuid = result switch
        {
            SavedPrivateMessage saved => saved.RecipientUuid,
            InvalidMessage invalidMessage => throw new HubException(invalidMessage.Error),
            UserNotFound userNotFound => throw new HubException(userNotFound.Error),
            InvalidChatParticipants invalidParticipants => throw new HubException(invalidParticipants.Error)
        };

        await Clients.User(recipientUuid.ToString()).ReceiveMessage(senderUsername, message);
    }
}
