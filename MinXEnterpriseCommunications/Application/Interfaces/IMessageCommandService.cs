namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IMessageCommandService
{
    Task<GroupMessageCommandResult> SaveGroupMessage(Guid senderUuid, Guid chatUuid, string text,
        CancellationToken cancellationToken = default);
    Task<MessageCommandResult> SavePrivateMessage(Guid senderUuid, string targetUsername, string text);
}
