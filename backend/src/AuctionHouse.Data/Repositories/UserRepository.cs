using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Data.Repositories;

public sealed class UserRepository : IUserRepository
{
    public UserRepository(ApplicationDbContext dbContext)
    {
    }

    public Task<ApplicationUser?> GetByIdAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Update(ApplicationUser user) =>
        throw new NotImplementedException();

    public void Delete(ApplicationUser user) =>
        throw new NotImplementedException();
}
