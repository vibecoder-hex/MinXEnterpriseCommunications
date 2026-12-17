using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Application;

public record IncorrectPassword(string Error);
public record UserNotFound(string Username, string Error);
public record ContactUserNotFound(Guid UserUuid, string Error);
public record InvalidContact(string Error);
public record ContactAlreadyExists(Guid UserUuid, string Error);
public record ContactNotFound(Guid ContactUuid, string Error);
public record InvalidUserSearch(string Error);
public record IsExists(string Username, string Error);
public record InvalidChatParticipants(string Error);
public record ChatNotFound(Guid ChatUuid, string Error);
public record InvalidMessage(string Error);
public record SavedPrivateMessage(Guid MessageUuid, Guid RecipientUuid);
public record InvalidMessageCursor(string Error);

public union AuthenticationResult(string, IncorrectPassword, UserNotFound);
public union UserQueryResult(UserProfileDto, UserNotFound);
public union ContactUserQueryResult(ContactUserDto, ContactUserNotFound);
public union ContactCommandResult(Guid, ContactUserNotFound, InvalidContact, ContactAlreadyExists);
public union DeleteContactResult(Guid, ContactNotFound);
public union UserSearchResult(List<UserSearchItemDto>, InvalidUserSearch);
public union UserCommandResult(UserProfileDto, IsExists, IncorrectPassword);
public union ChatCommandResult(Guid, InvalidChatParticipants);
public union DeleteChatResult(Guid, ChatNotFound);
public union OpenPrivateChatResult(PrivateChatDto, UserNotFound, InvalidChatParticipants);
public union MessageQueryResult(MessagePageDto, InvalidMessageCursor);
public union MessageCommandResult(SavedPrivateMessage, InvalidMessage, UserNotFound, InvalidChatParticipants);
public record SavedGroupMessage(List<Guid> MemberUuids);
public union GroupMessageCommandResult(SavedGroupMessage, InvalidMessage, InvalidChatParticipants);
