using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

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

    public void Update(ApplicationUser user) => _dbContext.Users.Update(user);

    public void Delete(ApplicationUser user) => _dbContext.Users.Remove(user);
}
