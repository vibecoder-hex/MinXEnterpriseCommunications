namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IMessageCommandService
{
    Task<Result<List<Guid>>> SaveGroupMessage(Guid senderUuid, Guid chatUuid, string text,
        CancellationToken cancellationToken = default);
    Task<Result<(Guid MessageUuid, Guid RecipientUuid)>> SavePrivateMessage(Guid senderUuid,
        string targetUsername, string text);
}
