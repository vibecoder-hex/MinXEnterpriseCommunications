namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface IChatCommandService
{
    Task<OpenPrivateChatResult> OpenPrivateChat(Guid senderUuid, string targetUsername);

    /// <summary>
    /// Gets or creates the private chat for the same pair of users in either direction.
    /// </summary>
    /// <returns>The chat UUID, or <see cref="InvalidChatParticipants"/> for empty or identical UUIDs.</returns>
    Task<ChatCommandResult> GetOrCreatePrivateChat(Guid senderUuid, Guid recipientUuid);
}
