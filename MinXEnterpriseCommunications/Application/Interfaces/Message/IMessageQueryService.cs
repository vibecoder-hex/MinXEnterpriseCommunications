using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IMessageQueryService
{
    Task<Result<MessagePageDto>> GetMessages(Guid chatUuid, Guid userUuid, Guid? before,
        CancellationToken cancellationToken = default);
}
