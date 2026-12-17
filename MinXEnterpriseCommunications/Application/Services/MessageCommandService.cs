using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class MessageCommandService : IMessageCommandService
{
    private readonly IChatCommandService _chatCommandService;
    private readonly IChatQueryRepository _chatQueryRepository;
    private readonly IMessageCommandRepository _messageCommandRepository;

    public MessageCommandService(
        IChatCommandService chatCommandService,
        IMessageCommandRepository messageCommandRepository,
        IChatQueryRepository chatQueryRepository)
    {
        _chatCommandService = chatCommandService;
        _chatQueryRepository = chatQueryRepository;
        _messageCommandRepository = messageCommandRepository;
    }

    public async Task<GroupMessageCommandResult> SaveGroupMessage(Guid senderUuid, Guid chatUuid, string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new InvalidMessage("A message is required.");

        var members = await _chatQueryRepository.GetGroupMemberUuids(chatUuid, senderUuid, cancellationToken);
        if (members.Count == 0)
            return new InvalidChatParticipants("You are not a member of this group.");

        await SaveMessage(senderUuid, chatUuid, text);

        return new SavedGroupMessage(members);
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
        var messageUuid = await SaveMessage(senderUuid, chat.ChatUuid, text);

        return new SavedPrivateMessage(messageUuid, chat.RecipientUuid);
    }

    private async Task<Guid> SaveMessage(Guid senderUuid, Guid chatUuid, string text)
    {
        var message = new Message
        {
            MessageUuid = Guid.NewGuid(),
            Text = text,
            Status = MessageStatus.Sent,
            SendingTime = DateTime.UtcNow,
            SenderUuid = senderUuid,
            ChatUuid = chatUuid
        };

        await _messageCommandRepository.AddMessage(message);
        await _messageCommandRepository.SaveChanges();

        return message.MessageUuid;
    }
}
