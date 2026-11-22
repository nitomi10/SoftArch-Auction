using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _dbContext;

    public UserRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ApplicationUser?> GetByIdAsync(long userId, CancellationToken cancellationToken) =>
        await _dbContext.Users.FindAsync([userId], cancellationToken);

    public Task<Balance?> GetBalanceAsync(long userId, CancellationToken cancellationToken) =>
        _dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new Balance(user.Balance, user.Hold))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> TryAdjustFundsAsync(
        long userId,
        decimal availableDelta,
        decimal lockedDelta,
        CancellationToken cancellationToken)
    {
        var concurrencyStamp = Guid.NewGuid().ToString();
        return await _dbContext.Users
            .Where(user => user.Id == userId
                           && user.Balance + availableDelta >= 0
                           && user.Hold + lockedDelta >= 0)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.Balance, user => user.Balance + availableDelta)
                .SetProperty(user => user.Hold, user => user.Hold + lockedDelta)
                .SetProperty(user => user.ConcurrencyStamp, concurrencyStamp), cancellationToken) > 0;
    }

    public void Update(ApplicationUser user) => _dbContext.Users.Update(user);

    public void Delete(ApplicationUser user) => _dbContext.Users.Remove(user);
}
