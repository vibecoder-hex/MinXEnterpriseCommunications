using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatQueryService
{
    Task<bool> IsChatMember(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default);
    Task<List<GroupChatDto>> GetGroupChats(Guid userUuid, CancellationToken cancellationToken = default);
    Task<List<ChatDto>> GetPrivateChats(Guid userUuid, CancellationToken cancellationToken = default);
    Task<Result<MessagePageDto>> GetMessages(Guid chatUuid, Guid userUuid, Guid? before,
        CancellationToken cancellationToken = default);
}
