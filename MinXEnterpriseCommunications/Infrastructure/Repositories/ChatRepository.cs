using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Domain.Enums;
using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Infrastructure.Repositories;

public class ChatQueryRepository : IChatQueryRepository
{
    private readonly MinXDbContext _dbContext;

    public ChatQueryRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Chat>> GetAllChats()
    {
        return await _dbContext.Chats
            .AsNoTracking()
            .ToListAsync();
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

    public async Task AddChat(Chat chat)
    {
        await _dbContext.Chats.AddAsync(chat);
    }

    public async Task DeleteChat(Guid chatUuid)
    {
        var chat = await _dbContext.Chats
            .Include(chat => chat.ChatMembers)
            .FirstOrDefaultAsync(chat => chat.ChatUuid == chatUuid);
        if (chat == null)
            return;

        _dbContext.ChatMembers.RemoveRange(chat.ChatMembers);
        _dbContext.Chats.Remove(chat);
    }

    public async Task SaveChanges()
    {
        await _dbContext.SaveChangesAsync();
    }
}
