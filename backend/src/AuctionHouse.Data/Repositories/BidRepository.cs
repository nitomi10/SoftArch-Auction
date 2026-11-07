using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Data.Repositories;

public sealed class BidRepository : IBidRepository
{
    public BidRepository(ApplicationDbContext dbContext)
    {
    }

    public Task<IReadOnlyList<Bid>> GetByAuctionAsync(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<Bid>> GetByBuyerAsync(
        long buyerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Add(Bid bid) =>
        throw new NotImplementedException();
}
