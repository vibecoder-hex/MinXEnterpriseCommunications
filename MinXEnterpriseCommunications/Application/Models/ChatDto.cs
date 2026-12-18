using System.ComponentModel.DataAnnotations;
using MinXEnterpriseCommunications.Domain.Enums;

namespace MinXEnterpriseCommunications.Application.Models;

public record OpenPrivateChatDto([Required, StringLength(256)] string Username);
public record CreateGroupChatDto([Required, MinLength(1)] Guid[] UserUuids, [StringLength(256)] string? Name = null);
public record ChatMemberDto(Guid UserUuid, string Username, string? MediaUrl, UserStatus Status, bool IsMe);
public record GroupChatDto(Guid ChatUuid, DateTime CreationTime, List<ChatMemberDto> Members, string? Name,
    MessageDto? LastMessage = null);
public record PrivateChatDto(Guid ChatUuid, Guid RecipientUuid, string RecipientUsername);
public record ChatDto(Guid ChatUuid, string RecipientUsername, DateTime CreationTime, MessageDto? LastMessage);
