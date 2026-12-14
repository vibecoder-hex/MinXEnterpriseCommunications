using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatQueryService
{
    Task<List<ChatDto>> GetPrivateChats(Guid userUuid, CancellationToken cancellationToken = default);
    Task<MessageQueryResult> GetMessages(Guid chatUuid, Guid userUuid, Guid? before,
        CancellationToken cancellationToken = default);
}
