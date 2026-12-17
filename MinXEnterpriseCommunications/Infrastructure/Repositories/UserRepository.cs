using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Infrastructure.Repositories;

public class UserQueryRepository : IUserQueryRepository
{
    private readonly MinXDbContext _dbContext;
    
    public UserQueryRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> UsersExist(Guid[] userUuids)
    {
        var count = await _dbContext.Users
            .AsNoTracking()
            .CountAsync(user => userUuids.Contains(user.UserUuid));

        return count == userUuids.Length;
    }

    public async Task<User?> GetUserByUsername(string username)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Username == username)
            .FirstOrDefaultAsync();
    }

    public async Task<List<User>> SearchUsersByUsername(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            return [];

        var escapedUsername = username
            .Replace("!", "!!")
            .Replace("%", "!%")
            .Replace("_", "!_");
        var pattern = $"%{escapedUsername}%";

        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => EF.Functions.ILike(user.Username, pattern, "!"))
            .OrderBy(user => user.Username)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserProfileDto?> GetUserProfileDataByUsername(string username)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Username == username)
            .Select(user => new UserProfileDto(
                user.Username,
                user.Email,
                user.Role,
                user.PhoneNumber,
                user.MediaUrl
                ))
            .FirstOrDefaultAsync();
    }

}

public class UserCommandRepository : IUserCommandRepository
{
    private readonly MinXDbContext _dbContext;
    
    public UserCommandRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddUser(User user)
    {
        await _dbContext.Users.AddAsync(user);
    }

    public async Task<User?> GetUserForUpdate(string username)
    {
        return await _dbContext.Users
            .FirstOrDefaultAsync(user => user.Username == username);
    }
    
    public async Task SaveChanges()
    {
        await _dbContext.SaveChangesAsync();
    }
}
