using AuctionHouse.Business.Entities;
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

    public Task<Bid> PlaceAsync(
        long buyerUserId,
        long auctionId,
        decimal amount,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<Bid>> GetAuctionHistoryAsync(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
