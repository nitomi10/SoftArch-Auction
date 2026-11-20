using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IBidService
{
    Task<BidDto> PlaceAsync(
        long buyerUserId,
        long auctionId,
        PlaceBidDto request,
        CancellationToken cancellationToken);

    /// <summary><paramref name="viewerUserId"/> sets <see cref="BidDto.IsMine"/>.</summary>
    Task<IReadOnlyList<BidDto>> GetAuctionHistoryAsync(
        long auctionId,
        long? viewerUserId,
        CancellationToken cancellationToken);
}
