namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatCommandService
{
    Task<ChatCommandResult> CreateGroupChat(Guid creatorUuid, Guid[] userUuids, string? name = null);
    Task<OpenPrivateChatResult> OpenPrivateChat(Guid senderUuid, string targetUsername);
    Task<DeleteChatResult> DeleteChat(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets or creates the private chat for the same pair of users in either direction.
    /// </summary>
    /// <returns>The chat UUID, or <see cref="InvalidChatParticipants"/> for empty or identical UUIDs.</returns>
    Task<ChatCommandResult> GetOrCreatePrivateChat(Guid senderUuid, Guid recipientUuid);
}
