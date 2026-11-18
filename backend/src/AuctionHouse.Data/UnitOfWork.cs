using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Data;

public sealed class UnitOfWork : IUnitOfWork
{
    public UnitOfWork(ApplicationDbContext dbContext)
    {
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
