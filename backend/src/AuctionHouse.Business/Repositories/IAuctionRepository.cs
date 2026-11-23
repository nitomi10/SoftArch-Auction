using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

/// <summary>Auctions are loaded with their seller, bids, media and tags.</summary>
public interface IAuctionRepository
{
    Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken);

    /// <summary><paramref name="now"/> resolves the status filter.</summary>
    Task<IReadOnlyList<Auction>> SearchAsync(
        AuctionQuery query,
        DateTime now,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Auction>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Auction>> GetByBidderAsync(
        long bidderUserId,
        CancellationToken cancellationToken);

    /// <summary>Ids of auctions that ended before <paramref name="now"/> and were not cancelled or closed early.</summary>
    Task<IReadOnlyList<long>> GetExpiredOpenIdsAsync(
        DateTime now,
        int take,
        CancellationToken cancellationToken);

    Task LockAsync(long auctionId, CancellationToken cancellationToken);

    void Add(Auction auction);

    void Update(Auction auction);

    void Delete(Auction auction);
}
