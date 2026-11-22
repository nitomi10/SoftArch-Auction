using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class AuctionService : IAuctionService
{
    private const int ExpiredAuctionBatchSize = 100;

    private readonly IAuctionRepository _auctionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuctionEventStream _eventStream;
    private readonly IUnitOfWork _unitOfWork;

    public AuctionService(
        IAuctionRepository auctionRepository,
        ITagRepository tagRepository,
        IMediaRepository mediaRepository,
        IMediaStorage mediaStorage,
        IAuctionEventStream eventStream,
        IUnitOfWork unitOfWork,
        IUserRepository userRepository)
    {
        _auctionRepository = auctionRepository;
        _userRepository = userRepository;
        _eventStream = eventStream;
        _unitOfWork = unitOfWork;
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

    public async Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var expiredAuctionIds = await _auctionRepository.GetExpiredOpenIdsAsync(
            now,
            ExpiredAuctionBatchSize,
            cancellationToken);

        foreach (var auctionId in expiredAuctionIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var auction = await _auctionRepository.GetByIdAsync(auctionId, cancellationToken);
            if (auction is null
                || auction.SettledAt is not null
                || auction.Cancellation
                || auction.EarlyCompletion
                || auction.EndDate > now)
                continue;

            if (auction.Leader is { } leader)
            {
                var buyer = await _userRepository.GetByIdAsync(leader.BuyerUserId, cancellationToken)
                    ?? throw new InvalidOperationException(
                        $"Winning bidder {leader.BuyerUserId} for auction {auctionId} was not found.");

                buyer.Hold -= AuctionFinancialRules.ReservedAmount(leader.Amount);
                auction.Seller.Balance += leader.Amount;
            }

            auction.SettledAt = now;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _eventStream.Publish(AuctionEvents.Closed, auctionId);
        }
    }
}
