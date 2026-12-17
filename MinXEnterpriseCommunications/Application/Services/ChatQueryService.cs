using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class ChatQueryService : IChatQueryService
{
    private const int PageSize = 50;
    private readonly IChatQueryRepository _chatQueryRepository;
    private readonly IMessageQueryRepository _messageQueryRepository;

    public ChatQueryService(IChatQueryRepository chatQueryRepository, IMessageQueryRepository messageQueryRepository)
    {
        _chatQueryRepository = chatQueryRepository;
        _messageQueryRepository = messageQueryRepository;
    }

    public async Task<bool> IsChatMember(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default)
    {
        return await _chatQueryRepository.IsChatMember(chatUuid, userUuid, cancellationToken);
    }

    public async Task<List<GroupChatDto>> GetGroupChats(Guid userUuid, CancellationToken cancellationToken = default)
    {
        return await _chatQueryRepository.GetGroupChats(userUuid, cancellationToken);
    }

    public async Task<List<ChatDto>> GetPrivateChats(Guid userUuid, CancellationToken cancellationToken = default)
    {
        var chats = await _chatQueryRepository.GetPrivateChats(userUuid, cancellationToken);
        return chats.OrderByDescending(chat => chat.LastMessage?.SendingTime ?? chat.CreationTime).ToList();
    }

    public async Task<MessageQueryResult> GetMessages(Guid chatUuid, Guid userUuid, Guid? before,
        CancellationToken cancellationToken = default)
    {
        (DateTime SendingTime, Guid MessageUuid)? cursor = null;
        if (before is Guid messageUuid)
        {
            var message = await _messageQueryRepository.GetMessageByUuid(messageUuid, userUuid);
            if (message == null || message.ChatUuid != chatUuid)
                return new InvalidMessageCursor("Message not found in this chat.");

            cursor = (message.SendingTime, message.MessageUuid);
        }

        var messages = await _messageQueryRepository.GetMessagesByChatUuid(
            chatUuid, userUuid, PageSize + 1, cursor, cancellationToken);
        var page = messages.Take(PageSize)
            .Reverse()
            .Select(message => new MessageDto(message.MessageUuid, message.Text,
                message.SendingTime, message.SenderUuid == userUuid, message.SenderUu?.Username))
            .ToList();

        return new MessagePageDto(page, messages.Count > PageSize);
    }
}
