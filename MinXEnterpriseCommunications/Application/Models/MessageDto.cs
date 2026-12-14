namespace MinXEnterpriseCommunications.Application.Models;

public record MessageDto(Guid MessageUuid, string Text, DateTime SendingTime, bool IsMine);
public record MessagePageDto(List<MessageDto> Messages, bool HasMore);
