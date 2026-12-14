using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class MessageCommandService : IMessageCommandService
{
    private readonly IChatCommandService _chatCommandService;
    private readonly IMessageCommandRepository _messageCommandRepository;

    public MessageCommandService(
        IChatCommandService chatCommandService,
        IMessageCommandRepository messageCommandRepository)
    {
        _chatCommandService = chatCommandService;
        _messageCommandRepository = messageCommandRepository;
    }

    public async Task<MessageCommandResult> SavePrivateMessage(Guid senderUuid, string targetUsername, string text)
    {
        if (string.IsNullOrWhiteSpace(targetUsername) || string.IsNullOrWhiteSpace(text))
            return new InvalidMessage("A recipient and message are required.");

        var chatResult = await _chatCommandService.OpenPrivateChat(senderUuid, targetUsername);
        if (chatResult is UserNotFound userNotFound)
            return userNotFound;
        if (chatResult is InvalidChatParticipants invalidParticipants)
            return invalidParticipants;

        var chat = (PrivateChatDto)chatResult.Value;
        var message = new Message
        {
            MessageUuid = Guid.NewGuid(),
            Text = text,
            Status = MessageStatus.Sent,
            SendingTime = DateTime.UtcNow,
            SenderUuid = senderUuid,
            ChatUuid = chat.ChatUuid
        };

        await _messageCommandRepository.AddMessage(message);
        await _messageCommandRepository.SaveChanges();

        return new SavedPrivateMessage(message.MessageUuid, chat.RecipientUuid);
    }
}
