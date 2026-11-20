using AuctionHouse.Business.Dtos;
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

    public Task<IReadOnlyList<AuctionDto>> SearchAsync(
        AuctionFilterDto filter,
        long? viewerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionDto?> GetByIdAsync(long auctionId, long? viewerUserId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionDto> CreateAsync(
        long sellerUserId,
        AuctionInputDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionDto> UpdateAsync(
        long sellerUserId,
        long auctionId,
        AuctionInputDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<AuctionDto>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<AuctionDto>> GetByBidderAsync(
        long bidderUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionImageDto> AddImageAsync(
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
