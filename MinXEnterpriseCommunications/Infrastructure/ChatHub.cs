using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Infrastructure;

public interface IChatClient
{
    Task ReceiveGroupMessage(Guid chatUuid, bool isMine);
    Task ReceiveMessage(string senderUsername, string message);
}

[Authorize]
public class ChatHub : Hub<IChatClient>
{
    private readonly IMessageCommandService _messageCommandService;
    private readonly IChatQueryService _chatQueryService;

    public ChatHub(IMessageCommandService messageCommandService, IChatQueryService chatQueryService)
    {
        _messageCommandService = messageCommandService;
        _chatQueryService = chatQueryService;
    }

    public async Task JoinGroup(Guid chatUuid)
    {
        if (!Guid.TryParse(Context.UserIdentifier, out var userUuid))
            throw new HubException("The authenticated user is missing identity claims.");

        if (!await _chatQueryService.IsChatMember(chatUuid, userUuid, Context.ConnectionAborted))
            throw new HubException("You are not a member of this chat.");

        await Groups.AddToGroupAsync(Context.ConnectionId, chatUuid.ToString(), Context.ConnectionAborted);
    }

    public async Task LeaveGroup(Guid chatUuid)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, chatUuid.ToString(), Context.ConnectionAborted);
    }

    public async Task SendMessageToGroup(Guid chatUuid, string message)
    {
        if (!Guid.TryParse(Context.UserIdentifier, out var senderUuid))
            throw new HubException("The authenticated user is missing identity claims.");

        var result = await _messageCommandService.SaveGroupMessage(senderUuid, chatUuid, message,
            Context.ConnectionAborted);
        var members = result switch
        {
            SavedGroupMessage saved => saved.MemberUuids,
            InvalidMessage invalid => throw new HubException(invalid.Error),
            InvalidChatParticipants invalid => throw new HubException(invalid.Error)
        };

        var recipients = members.Where(userUuid => userUuid != senderUuid)
            .Select(userUuid => userUuid.ToString()).ToList();
        await Task.WhenAll(
            Clients.Users(recipients).ReceiveGroupMessage(chatUuid, false),
            Clients.User(senderUuid.ToString()).ReceiveGroupMessage(chatUuid, true));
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
