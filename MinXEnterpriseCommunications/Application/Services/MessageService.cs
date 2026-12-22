using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class MessageQueryService : IMessageQueryService
{
    private const int PageSize = 50;
    private readonly IMessageQueryRepository _messageQueryRepository;

    public MessageQueryService(IMessageQueryRepository messageQueryRepository)
    {
        _messageQueryRepository = messageQueryRepository;
    }

    public async Task<Result<MessagePageDto>> GetMessages(Guid chatUuid, Guid userUuid, Guid? before,
        CancellationToken cancellationToken = default)
    {
        (DateTime SendingTime, Guid MessageUuid)? cursor = null;
        if (before is Guid messageUuid)
        {
            var message = await _messageQueryRepository.GetMessageByUuid(messageUuid, userUuid);
            if (message == null || message.ChatUuid != chatUuid)
                return Result<MessagePageDto>.Failure("Message not found in this chat.");

            cursor = (message.SendingTime, message.MessageUuid);
        }

        var messages = await _messageQueryRepository.GetMessagesByChatUuid(
            chatUuid, userUuid, PageSize + 1, cursor, cancellationToken);
        var page = messages.Take(PageSize)
            .Reverse()
            .Select(message => new MessageDto(message.MessageUuid, message.Text,
                message.SendingTime, message.SenderUuid == userUuid, message.SenderUu?.Username))
            .ToList();

        return Result<MessagePageDto>.Success(new MessagePageDto(page, messages.Count > PageSize));
    }
}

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

    public async Task<Result<SavedMessageDto>> SaveGroupMessage(Guid senderUuid, Guid chatUuid, string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Result<SavedMessageDto>.Failure("A message is required.");

        var members = await _chatQueryRepository.GetGroupMemberUuids(chatUuid, senderUuid, cancellationToken);
        if (members.Count == 0)
            return Result<SavedMessageDto>.Failure("You are not a member of this group.");

        var message = await SaveMessage(senderUuid, chatUuid, text);

        return Result<SavedMessageDto>.Success(new SavedMessageDto(chatUuid, message, members));
    }

    public async Task<Result<SavedMessageDto>> SavePrivateMessage(Guid senderUuid,
        string targetUsername, string text)
    {
        if (string.IsNullOrWhiteSpace(targetUsername) || string.IsNullOrWhiteSpace(text))
            return Result<SavedMessageDto>.Failure("A recipient and message are required.");

        var chatResult = await _chatCommandService.OpenPrivateChat(senderUuid, targetUsername);
        if (!chatResult.IsSuccess)
            return Result<SavedMessageDto>.Failure(chatResult.Error, chatResult.ErrorType.Value);

        var chat = chatResult.Value;
        var message = await SaveMessage(senderUuid, chat.ChatUuid, text);

        return Result<SavedMessageDto>.Success(new SavedMessageDto(chat.ChatUuid, message, [chat.RecipientUuid]));
    }

    private async Task<MessageDto> SaveMessage(Guid senderUuid, Guid chatUuid, string text)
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

        return new MessageDto(message.MessageUuid, message.Text, message.SendingTime, true);
    }
}
