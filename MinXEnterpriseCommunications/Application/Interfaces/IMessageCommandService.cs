namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IMessageCommandService
{
    Task<MessageCommandResult> SavePrivateMessage(Guid senderUuid, string targetUsername, string text);
}
