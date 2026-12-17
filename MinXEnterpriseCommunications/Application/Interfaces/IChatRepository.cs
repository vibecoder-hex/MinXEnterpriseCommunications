using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatQueryRepository
{
    Task<List<Guid>> GetGroupMemberUuids(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default);
    Task<bool> IsChatMember(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default);
    Task<List<GroupChatDto>> GetGroupChats(Guid userUuid, CancellationToken cancellationToken = default);
    Task<List<ChatDto>> GetPrivateChats(Guid userUuid, CancellationToken cancellationToken = default);
    Task<Chat?> GetChatByUserUuids(Guid firstUserUuid, Guid secondUserUuid);
}

public interface IChatCommandRepository
{
    Task<Guid> WithPrivateChatLock(Guid firstUserUuid, Guid secondUserUuid, Func<Task<Guid>> action);
    Task AddChat(Chat chat);
    Task<bool> DeleteChat(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default);
    Task SaveChanges();
}
