using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

public interface IBidService
{
    Task<Bid> PlaceAsync(
        long buyerUserId,
        long auctionId,
        decimal amount,
        CancellationToken cancellationToken);

    /// <summary>The auction's bids, highest first.</summary>
    Task<IReadOnlyList<Bid>> GetAuctionHistoryAsync(long auctionId, CancellationToken cancellationToken);
}
