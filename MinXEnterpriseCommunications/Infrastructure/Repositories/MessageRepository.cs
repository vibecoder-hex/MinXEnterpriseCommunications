using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Infrastructure.Repositories;

public class MessageQueryRepository : IMessageQueryRepository
{
    private readonly MinXDbContext _dbContext;

    public MessageQueryRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Message?> GetMessageByUuid(Guid messageUuid, Guid userUuid)
    {
        return await _dbContext.Messages
            .AsNoTracking()
            .Where(message => message.MessageUuid == messageUuid
                && message.ChatUu.ChatMembers.Any(member => member.UserUuid == userUuid))
            .FirstOrDefaultAsync();
    }

    public async Task<List<Message>> GetMessagesByChatUuid(Guid chatUuid, Guid userUuid, int count = 50,
        (DateTime SendingTime, Guid MessageUuid)? before = null, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        var messages = _dbContext.Messages
            .AsNoTracking()
            .Include(message => message.SenderUu)
            .Where(message => message.ChatUuid == chatUuid
                && message.ChatUu.ChatMembers.Any(member => member.UserUuid == userUuid));

        if (before is { } cursor)
            messages = messages.Where(message => message.SendingTime < cursor.SendingTime
                || (message.SendingTime == cursor.SendingTime && message.MessageUuid.CompareTo(cursor.MessageUuid) < 0));

        return await messages
            .OrderByDescending(message => message.SendingTime)
            .ThenByDescending(message => message.MessageUuid)
            .Take(count)
            .ToListAsync(cancellationToken);
    }
}

public class MessageCommandRepository : IMessageCommandRepository
{
    private readonly MinXDbContext _dbContext;

    public MessageCommandRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddMessage(Message message)
    {
        await _dbContext.Messages.AddAsync(message);
    }

    public async Task<Message?> GetMessageForUpdate(Guid messageUuid)
    {
        return await _dbContext.Messages
            .FirstOrDefaultAsync(message => message.MessageUuid == messageUuid);
    }

    public async Task DeleteMessage(Guid messageUuid)
    {
        var message = await GetMessageForUpdate(messageUuid);
        if (message == null)
            return;

        _dbContext.Messages.Remove(message);
    }

    public async Task SaveChanges()
    {
        await _dbContext.SaveChangesAsync();
    }
}
