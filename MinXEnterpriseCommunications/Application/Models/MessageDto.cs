namespace MinXEnterpriseCommunications.Application.Models;

public record MessageDto(Guid MessageUuid, string Text, DateTime SendingTime, bool IsMine, string? SenderUsername = null);
public record MessagePageDto(List<MessageDto> Messages, bool HasMore);
public record SavedMessageDto(Guid ChatUuid, MessageDto Message, List<Guid> RecipientUuids);
