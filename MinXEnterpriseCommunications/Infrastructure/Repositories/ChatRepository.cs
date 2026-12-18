using System.Data;
using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Infrastructure.Repositories;

public class ChatQueryRepository : IChatQueryRepository
{
    private readonly MinXDbContext _dbContext;

    public ChatQueryRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Guid>> GetGroupMemberUuids(Guid chatUuid, Guid userUuid,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Chats
            .AsNoTracking()
            .Where(chat => chat.ChatUuid == chatUuid && chat.Type == ChatType.Public
                && chat.ChatMembers.Any(member => member.UserUuid == userUuid))
            .SelectMany(chat => chat.ChatMembers.Select(member => member.UserUuid))
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsChatMember(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ChatMembers
            .AsNoTracking()
            .AnyAsync(member => member.ChatUuid == chatUuid && member.UserUuid == userUuid, cancellationToken);
    }

    public async Task<List<GroupChatDto>> GetGroupChats(Guid userUuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Chats
            .AsNoTracking()
            .Where(chat => chat.Type == ChatType.Public
                && chat.ChatMembers.Any(member => member.UserUuid == userUuid))
            .OrderByDescending(chat => chat.CreationTime)
            .Select(chat => new GroupChatDto(
                chat.ChatUuid,
                chat.CreationTime,
                chat.ChatMembers.Select(member => new ChatMemberDto(
                    member.UserUuid,
                    member.User.Username,
                    member.User.MediaUrl,
                    member.User.Status,
                    member.UserUuid == userUuid)).ToList(),
                chat.Name,
                chat.Messages.OrderByDescending(message => message.SendingTime)
                    .ThenByDescending(message => message.MessageUuid)
                    .Select(message => new MessageDto(message.MessageUuid, message.Text,
                        message.SendingTime, message.SenderUuid == userUuid, message.SenderUu.Username))
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ChatDto>> GetPrivateChats(Guid userUuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Chats
            .AsNoTracking()
            .Where(chat => chat.Type == ChatType.Private
                && chat.ChatMembers.Count == 2
                && chat.ChatMembers.Any(member => member.UserUuid == userUuid))
            .Select(chat => new ChatDto(
                chat.ChatUuid,
                chat.ChatMembers.Where(member => member.UserUuid != userUuid)
                    .Select(member => member.User.Username).First(),
                chat.CreationTime,
                chat.Messages.OrderByDescending(message => message.SendingTime)
                    .ThenByDescending(message => message.MessageUuid)
                    .Select(message => new MessageDto(message.MessageUuid, message.Text,
                        message.SendingTime, message.SenderUuid == userUuid))
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task<Chat?> GetChatByUserUuids(Guid firstUserUuid, Guid secondUserUuid)
    {
        if (firstUserUuid == secondUserUuid)
            return null;

        return await _dbContext.Chats
            .AsNoTracking()
            .Where(chat => chat.Type == ChatType.Private
                && chat.ChatMembers.Count == 2
                && chat.ChatMembers.Any(member => member.UserUuid == firstUserUuid)
                && chat.ChatMembers.Any(member => member.UserUuid == secondUserUuid))
            .FirstOrDefaultAsync();
    }
}

public class ChatCommandRepository : IChatCommandRepository
{
    private readonly MinXDbContext _dbContext;

    public ChatCommandRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> WithPrivateChatLock(Guid firstUserUuid, Guid secondUserUuid, Func<Task<Guid>> action)
    {
        if (firstUserUuid.CompareTo(secondUserUuid) > 0)
            (firstUserUuid, secondUserUuid) = (secondUserUuid, firstUserUuid);

        string lockKey = $"private_chat:{firstUserUuid}:{secondUserUuid}";
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await _dbContext.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))");

        var chatUuid = await action();
        await transaction.CommitAsync();

        return chatUuid;
    }

    public async Task AddChat(Chat chat)
    {
        await _dbContext.Chats.AddAsync(chat);
    }

    public async Task<bool> DeleteChat(Guid chatUuid, Guid userUuid, CancellationToken cancellationToken = default)
    {
        var chat = await _dbContext.Chats
            .Include(chat => chat.ChatMembers)
            .FirstOrDefaultAsync(chat => chat.ChatUuid == chatUuid
                && chat.ChatMembers.Any(member => member.UserUuid == userUuid), cancellationToken);
        if (chat == null)
            return false;

        if (chat.Type == ChatType.Private)
        {
            _dbContext.ChatMembers.RemoveRange(chat.ChatMembers);
            _dbContext.Chats.Remove(chat);
        }
        else
        {
            // Leaving a group does not remove its history for the other members.
            var member = chat.ChatMembers.Single(member => member.UserUuid == userUuid);
            _dbContext.ChatMembers.Remove(member);
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task SaveChanges()
    {
        await _dbContext.SaveChangesAsync();
    }
}
