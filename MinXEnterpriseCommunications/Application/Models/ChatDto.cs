using System.ComponentModel.DataAnnotations;

namespace MinXEnterpriseCommunications.Application.Models;

public record OpenPrivateChatDto([Required, StringLength(256)] string Username);
public record PrivateChatDto(Guid ChatUuid, Guid RecipientUuid, string RecipientUsername);
public record ChatDto(Guid ChatUuid, string RecipientUsername, DateTime CreationTime, MessageDto? LastMessage);
