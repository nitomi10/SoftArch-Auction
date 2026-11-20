using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class BidService : IBidService
{
    public BidService(
        IAuctionRepository auctionRepository,
        IBidRepository bidRepository,
        IUserRepository userRepository,
        IAuctionEventStream eventStream,
        IUnitOfWork unitOfWork)
    {
    }

    public Task<BidDto> PlaceAsync(
        long buyerUserId,
        long auctionId,
        PlaceBidDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<BidDto>> GetAuctionHistoryAsync(
        long auctionId,
        long? viewerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
