using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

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

public class ChatCommandService : IChatCommandService
{
    private readonly IChatQueryRepository _chatQueryRepository;
    private readonly IChatCommandRepository _chatCommandRepository;
    private readonly IUserQueryRepository _userQueryRepository;

    public ChatCommandService(
        IChatQueryRepository chatQueryRepository,
        IChatCommandRepository chatCommandRepository,
        IUserQueryRepository userQueryRepository)
    {
        _chatQueryRepository = chatQueryRepository;
        _chatCommandRepository = chatCommandRepository;
        _userQueryRepository = userQueryRepository;
    }

    public async Task<Result<Guid>> CreateGroupChat(Guid creatorUuid, Guid[] userUuids, string? name = null)
    {
        var members = userUuids.Prepend(creatorUuid).Distinct().ToArray();
        if (members.Length < 2 || members.Contains(Guid.Empty))
            return Result<Guid>.Failure("A group requires the creator and at least one other user.");

        if (!await _userQueryRepository.UsersExist(members))
            return Result<Guid>.Failure("One or more users do not exist.");

        var chatUuid = Guid.NewGuid();
        var chat = new Chat
        {
            ChatUuid = chatUuid,
            CreationTime = DateTime.UtcNow,
            Type = ChatType.Public,
            Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
            ChatMembers = members.Select(userUuid => new ChatMember
            {
                ChatMemberUuid = Guid.NewGuid(),
                UserUuid = userUuid,
                ChatUuid = chatUuid
            }).ToList()
        };

        await _chatCommandRepository.AddChat(chat);
        await _chatCommandRepository.SaveChanges();

        return Result<Guid>.Success(chatUuid);
    }

    public async Task<Result<PrivateChatDto>> OpenPrivateChat(Guid senderUuid, string targetUsername)
    {
        var recipient = await _userQueryRepository.GetUserByUsername(targetUsername);
        if (recipient == null)
            return Result<PrivateChatDto>.Failure("Recipient not found.", ErrorType.NotFound);

        var result = await GetOrCreatePrivateChat(senderUuid, recipient.UserUuid);
        if (!result.IsSuccess)
            return Result<PrivateChatDto>.Failure(result.Error, result.ErrorType.Value);

        return Result<PrivateChatDto>.Success(new PrivateChatDto(result.Value, recipient.UserUuid, recipient.Username));
    }

    public async Task<Result<Guid>> DeleteChat(Guid chatUuid, Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        if (!await _chatCommandRepository.DeleteChat(chatUuid, userUuid, cancellationToken))
            return Result<Guid>.Failure("Chat not found.", ErrorType.NotFound);

        return Result<Guid>.Success(chatUuid);
    }

    public async Task<Result<Guid>> GetOrCreatePrivateChat(Guid senderUuid, Guid recipientUuid)
    {
        if (senderUuid == Guid.Empty || recipientUuid == Guid.Empty || senderUuid == recipientUuid)
            return Result<Guid>.Failure("A private chat requires two distinct users.");

        // Look up the chat after acquiring the pair's lock, so the lookup can see
        // a chat committed by a concurrent request while this one was waiting.
        var chatUuid = await _chatCommandRepository.WithPrivateChatLock(senderUuid, recipientUuid, async () =>
        {
            var existingChat = await _chatQueryRepository.GetChatByUserUuids(senderUuid, recipientUuid);
            if (existingChat != null)
                return existingChat.ChatUuid;

            var newChatUuid = Guid.NewGuid();
            var chat = new Chat
            {
                ChatUuid = newChatUuid,
                CreationTime = DateTime.UtcNow,
                Type = ChatType.Private,
                ChatMembers =
                [
                    new ChatMember
                    {
                        ChatMemberUuid = Guid.NewGuid(),
                        UserUuid = senderUuid,
                        ChatUuid = newChatUuid
                    },
                    new ChatMember
                    {
                        ChatMemberUuid = Guid.NewGuid(),
                        UserUuid = recipientUuid,
                        ChatUuid = newChatUuid
                    }
                ]
            };

            // Adding the chat tracks both members so all three rows are saved in one transaction.
            await _chatCommandRepository.AddChat(chat);
            await _chatCommandRepository.SaveChanges();

            return chat.ChatUuid;
        });

        return Result<Guid>.Success(chatUuid);
    }
}
