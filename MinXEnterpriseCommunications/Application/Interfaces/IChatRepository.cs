using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatQueryRepository
{
    Task<List<ChatDto>> GetPrivateChats(Guid userUuid, CancellationToken cancellationToken = default);
    Task<Chat?> GetChatByUserUuids(Guid firstUserUuid, Guid secondUserUuid);
}

public interface IChatCommandRepository
{
    Task<Guid> WithPrivateChatLock(Guid firstUserUuid, Guid secondUserUuid, Func<Task<Guid>> action);
    Task AddChat(Chat chat);
    Task DeleteChat(Guid chatUuid);
    Task SaveChanges();
}
