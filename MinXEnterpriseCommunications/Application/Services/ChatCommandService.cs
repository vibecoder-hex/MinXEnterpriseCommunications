using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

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

    public async Task<ChatCommandResult> CreateGroupChat(Guid creatorUuid, Guid[] userUuids, string? name = null)
    {
        var members = userUuids.Prepend(creatorUuid).Distinct().ToArray();
        if (members.Length < 2 || members.Contains(Guid.Empty))
            return new InvalidChatParticipants("A group requires the creator and at least one other user.");

        if (!await _userQueryRepository.UsersExist(members))
            return new InvalidChatParticipants("One or more users do not exist.");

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

        return chatUuid;
    }

    public async Task<OpenPrivateChatResult> OpenPrivateChat(Guid senderUuid, string targetUsername)
    {
        var recipient = await _userQueryRepository.GetUserByUsername(targetUsername);
        if (recipient == null)
            return new UserNotFound(targetUsername, "Recipient not found.");

        var result = await GetOrCreatePrivateChat(senderUuid, recipient.UserUuid);
        return result switch
        {
            Guid chatUuid => new PrivateChatDto(chatUuid, recipient.UserUuid, recipient.Username),
            InvalidChatParticipants invalidParticipants => invalidParticipants
        };
    }

    public async Task<DeleteChatResult> DeleteChat(Guid chatUuid, Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        if (!await _chatCommandRepository.DeleteChat(chatUuid, userUuid, cancellationToken))
            return new ChatNotFound(chatUuid, "Chat not found.");

        return chatUuid;
    }

    public async Task<ChatCommandResult> GetOrCreatePrivateChat(Guid senderUuid, Guid recipientUuid)
    {
        if (senderUuid == Guid.Empty || recipientUuid == Guid.Empty || senderUuid == recipientUuid)
            return new InvalidChatParticipants("A private chat requires two distinct users.");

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

        return chatUuid;
    }
}
