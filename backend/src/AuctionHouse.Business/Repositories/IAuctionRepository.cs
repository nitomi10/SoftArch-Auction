using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface IAuctionRepository
{
    Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Auction>> SearchAsync(
        AuctionSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<int> CountAsync(AuctionSearchCriteria criteria, CancellationToken cancellationToken);

    Task<IReadOnlyList<Auction>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<long>> GetExpiredOpenIdsAsync(
        DateTime now,
        int take,
        CancellationToken cancellationToken);

    void Add(Auction auction);

    void Update(Auction auction);

    void Delete(Auction auction);
}
