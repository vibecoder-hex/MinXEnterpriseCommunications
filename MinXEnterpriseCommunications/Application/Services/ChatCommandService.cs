using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Services;

public class ChatCommandService : IChatCommandService
{
    private readonly IChatQueryRepository _chatQueryRepository;
    private readonly IChatCommandRepository _chatCommandRepository;

    public ChatCommandService(IChatQueryRepository chatQueryRepository, IChatCommandRepository chatCommandRepository)
    {
        _chatQueryRepository = chatQueryRepository;
        _chatCommandRepository = chatCommandRepository;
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
