using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data.Repositories;

public sealed class BidRepository : IBidRepository
{
    private readonly ApplicationDbContext _dbContext;

    public BidRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Bid>> GetByAuctionAsync(
        long auctionId,
        CancellationToken cancellationToken) =>
        await _dbContext.Bids.AsNoTracking()
            .Where(bid => bid.AuctionId == auctionId)
            .OrderByDescending(bid => bid.Amount)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Bid>> GetByBuyerAsync(
        long buyerUserId,
        CancellationToken cancellationToken) =>
        await _dbContext.Bids.AsNoTracking()
            .Where(bid => bid.BuyerUserId == buyerUserId)
            .OrderByDescending(bid => bid.PlacedAt)
            .ToListAsync(cancellationToken);

    public void Add(Bid bid) => _dbContext.Bids.Add(bid);
}
