using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface IBidRepository
{
    Task<IReadOnlyList<Bid>> GetByAuctionAsync(
        long auctionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Bid>> GetByBuyerAsync(
        long buyerUserId,
        CancellationToken cancellationToken);

    void Add(Bid bid);
}
