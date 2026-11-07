using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Data.Repositories;

public sealed class AuctionRepository : IAuctionRepository
{
    public AuctionRepository(ApplicationDbContext dbContext)
    {
    }

    public Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<Auction>> SearchAsync(
        AuctionSearchCriteria criteria,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<int> CountAsync(AuctionSearchCriteria criteria, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<Auction>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<long>> GetExpiredOpenIdsAsync(
        DateTime now,
        int take,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Add(Auction auction) =>
        throw new NotImplementedException();

    public void Update(Auction auction) =>
        throw new NotImplementedException();

    public void Delete(Auction auction) =>
        throw new NotImplementedException();
}
