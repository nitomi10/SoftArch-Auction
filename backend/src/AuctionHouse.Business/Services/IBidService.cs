using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IBidService
{
    Task<BidDto> PlaceAsync(
        long buyerUserId,
        long auctionId,
        PlaceBidDto request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<BidHistoryItemDto>> GetAuctionHistoryAsync(
        long auctionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MyBidDto>> GetByBuyerAsync(
        long buyerUserId,
        CancellationToken cancellationToken);
}
