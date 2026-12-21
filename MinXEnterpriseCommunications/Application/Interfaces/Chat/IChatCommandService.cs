using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatCommandService
{
    Task<Result<Guid>> CreateGroupChat(Guid creatorUuid, Guid[] userUuids, string? name = null);
    Task<Result<PrivateChatDto>> OpenPrivateChat(Guid senderUuid, string targetUsername);
    Task<Result<Guid>> DeleteChat(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or creates the private chat for the same pair of users in either direction.
    /// </summary>
    /// <returns>The chat UUID, or a validation error for empty or identical UUIDs.</returns>
    Task<Result<Guid>> GetOrCreatePrivateChat(Guid senderUuid, Guid recipientUuid);
}
