using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class BidService : IBidService
{
    public BidService(
        IAuctionRepository auctionRepository,
        IBidRepository bidRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
    }

    public Task<BidDto> PlaceAsync(
        long buyerUserId,
        long auctionId,
        PlaceBidDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<BidHistoryItemDto>> GetAuctionHistoryAsync(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<MyBidDto>> GetByBuyerAsync(
        long buyerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
