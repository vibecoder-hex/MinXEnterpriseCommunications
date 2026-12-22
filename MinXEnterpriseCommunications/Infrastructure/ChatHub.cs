using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Infrastructure;

public interface IChatClient
{
    Task ReceiveMessage(Guid chatUuid, MessageDto message);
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
        string? senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;
        if (!Guid.TryParse(Context.UserIdentifier, out var senderUuid) || string.IsNullOrEmpty(senderUsername))
            throw new HubException("The authenticated user is missing identity claims.");

        var result = await _messageCommandService.SaveGroupMessage(senderUuid, chatUuid, message,
            Context.ConnectionAborted);
        if (!result.IsSuccess)
            throw new HubException(result.Error);

        await DeliverMessage(result.Value, senderUuid, senderUsername);
    }

    public async Task SendMessageToUser(string targetUsername, string message)
    {
        string? senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;
        if (!Guid.TryParse(Context.UserIdentifier, out var senderUuid) || string.IsNullOrEmpty(senderUsername))
            throw new HubException("The authenticated user is missing identity claims.");

        var result = await _messageCommandService.SavePrivateMessage(senderUuid, targetUsername, message);
        if (!result.IsSuccess)
            throw new HubException(result.Error);

        await DeliverMessage(result.Value, senderUuid, senderUsername);
    }

    private async Task DeliverMessage(SavedMessageDto saved, Guid senderUuid, string senderUsername)
    {
        var recipients = saved.RecipientUuids.Where(userUuid => userUuid != senderUuid)
            .Select(userUuid => userUuid.ToString()).ToList();
        var received = saved.Message with { IsMine = false, SenderUsername = senderUsername };

        await Task.WhenAll(
            Clients.Users(recipients).ReceiveMessage(saved.ChatUuid, received),
            Clients.User(senderUuid.ToString()).ReceiveMessage(saved.ChatUuid, saved.Message));
    }
}
