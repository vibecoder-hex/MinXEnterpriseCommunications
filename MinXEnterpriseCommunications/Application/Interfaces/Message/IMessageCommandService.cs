using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IMessageCommandService
{
    Task<Result<SavedMessageDto>> SaveGroupMessage(Guid senderUuid, Guid chatUuid, string text,
        CancellationToken cancellationToken = default);
    Task<Result<SavedMessageDto>> SavePrivateMessage(Guid senderUuid,
        string targetUsername, string text);
}
