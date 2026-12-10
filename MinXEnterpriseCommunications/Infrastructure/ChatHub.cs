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
    private readonly IUserQueryRepository _userQueryRepository;
    private readonly IChatCommandService _chatCommandService;

    public ChatHub(IUserQueryRepository userQueryRepository, IChatCommandService chatCommandService)
    {
        _userQueryRepository = userQueryRepository;
        _chatCommandService = chatCommandService;
    }

    public async Task SendMessageToUser(string targetUsername, string message)
    {
        string? senderUsername = Context.User?.FindFirst(ClaimTypes.Name)?.Value;
        if (!Guid.TryParse(Context.UserIdentifier, out var senderUuid) || string.IsNullOrEmpty(senderUsername))
            throw new HubException("The authenticated user is missing identity claims.");

        if (string.IsNullOrWhiteSpace(targetUsername) || string.IsNullOrWhiteSpace(message))
            throw new HubException("A recipient and message are required.");

        var recipient = await _userQueryRepository.GetUserByUsername(targetUsername);
        if (recipient == null)
            throw new HubException("Recipient not found.");

        var chatResult = await _chatCommandService.GetOrCreatePrivateChat(senderUuid, recipient.UserUuid);
        if (chatResult is InvalidChatParticipants invalidParticipants)
            throw new HubException(invalidParticipants.Error);

        await Clients.User(recipient.UserUuid.ToString()).ReceiveMessage(senderUsername, message);
    }
}
