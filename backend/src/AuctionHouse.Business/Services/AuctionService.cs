using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class AuctionService : IAuctionService
{
    private readonly IAuctionRepository _auctionRepository;
    private readonly IUserRepository _userRepository;
    private readonly TimeProvider _timeProvider;
    private readonly IAuctionEventStream _eventStream;

    public AuctionService(
        IAuctionRepository auctionRepository,
        IUserRepository userRepository,
        ITagRepository tagRepository,
        IMediaRepository mediaRepository,
        IMediaStorage mediaStorage,
        IAuctionEventStream eventStream,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _auctionRepository = auctionRepository;
        _userRepository = userRepository;
        _timeProvider = timeProvider;
        _eventStream = eventStream;
    }

    public Task<IReadOnlyList<Auction>> SearchAsync(AuctionQuery query, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Auction> CreateAsync(
        long sellerUserId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Auction> UpdateAsync(
        long sellerUserId,
        long auctionId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<Auction>> GetBySellerAsync(        long sellerUserId,         CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<Auction>> GetByBidderAsync(        long bidderUserId,         CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public async Task PrepareForUserDeletionAsync(long userId, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var bidderAuctions = await _auctionRepository.GetByBidderAsync(userId, cancellationToken);
        if (bidderAuctions.Any(auction => auction.GetStatus(now) == AuctionStatus.Active))
            throw new ConflictException("Your account cannot be deleted while you have bids on active auctions.");

        var sellerAuctions = await _auctionRepository.GetBySellerAsync(userId, cancellationToken);
        var deletedAuctionIds = new List<long>();
        var cancelledAuctionIds = new List<long>();
        foreach (var auction in sellerAuctions)
        {
            switch (auction.GetStatus(now))
            {
                case AuctionStatus.Upcoming:
                    _auctionRepository.Delete(auction);
                    deletedAuctionIds.Add(auction.AuctionId);
                    break;
                case AuctionStatus.Active:
                    if (auction.Leader is { } leader)
                    {
                        var leaderUserId = leader.BuyerUserId
                            ?? throw new InvalidOperationException("The leading bid has no buyer.");
                        var reserved = leader.Amount + Math.Ceiling(leader.Amount * 0.05m);
                        if (!await _userRepository.TryAdjustFundsAsync(
                                leaderUserId, reserved, -reserved, cancellationToken))
                        {
                            if (await _userRepository.GetByIdAsync(leaderUserId, cancellationToken) is null)
                                throw new InvalidOperationException("The leading bidder no longer exists.");
                            throw new InvalidOperationException("The leading bidder's held balance is below the reserved bid amount.");
                        }
                    }

                    auction.Cancellation = true;
                    _auctionRepository.Update(auction);
                    cancelledAuctionIds.Add(auction.AuctionId);
                    break;
            }
        }

        foreach (var auctionId in deletedAuctionIds)
            _eventStream.Publish(AuctionEvents.Deleted, auctionId);
        foreach (var auctionId in cancelledAuctionIds)
            _eventStream.Publish(AuctionEvents.Cancelled, auctionId);
    }

    public async Task<Media> AddImageAsync(
        long sellerUserId,
        long auctionId,
        Stream image,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task RemoveImageAsync(
        long sellerUserId,
        long auctionId,
        long imageId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
