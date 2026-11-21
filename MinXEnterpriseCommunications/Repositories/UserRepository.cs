using Microsoft.EntityFrameworkCore;
using MinXEnterpriseCommunications.Domain.Models;
using MinXEnterpriseCommunications.Infrastructure;

namespace MinXEnterpriseCommunications.Repositories;

public interface IUserQueryRepository
{
    Task<User?> GetUserByUsernme(string username);
}

public interface IUserCommandRepository
{
    Task AddUser(User user);
    Task SaveChanges();
}

public class UserQueryRepository : IUserQueryRepository
{
    private readonly MinXDbContext _dbContext;
    
    public UserQueryRepository(MinXDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> GetUserByUsernme(string username)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Username == username);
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
    
    public async Task SaveChanges()
    {
        await _dbContext.SaveChangesAsync();
    }
}