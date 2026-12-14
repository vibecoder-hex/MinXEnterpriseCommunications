using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IMessageQueryRepository
{
    Task<Message?> GetMessageByUuid(Guid messageUuid, Guid userUuid);

    /// <summary>
    /// Returns messages newest first. Pass the last message's sending time and UUID to load older messages.
    /// </summary>
    Task<List<Message>> GetMessagesByChatUuid(Guid chatUuid, Guid userUuid, int count = 50,
        (DateTime SendingTime, Guid MessageUuid)? before = null, CancellationToken cancellationToken = default);
}

public interface IMessageCommandRepository
{
    Task AddMessage(Message message);
    Task<Message?> GetMessageForUpdate(Guid messageUuid);
    Task DeleteMessage(Guid messageUuid);
    Task SaveChanges();
}
