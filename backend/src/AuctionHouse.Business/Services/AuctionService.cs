using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class AuctionService : IAuctionService
{
    public AuctionService(
        IAuctionRepository auctionRepository,
        ITagRepository tagRepository,
        IMediaRepository mediaRepository,
        IMediaStorage mediaStorage,
        IAuctionEventStream eventStream,
        IUnitOfWork unitOfWork)
    {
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

    public Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
