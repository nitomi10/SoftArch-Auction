using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

/// <summary><c>viewerUserId</c> is the signed-in user, if any, and sets <see cref="AuctionDto.IsLeading"/>.</summary>
public interface IAuctionService
{
    Task<IReadOnlyList<AuctionDto>> SearchAsync(
        AuctionFilterDto filter,
        long? viewerUserId,
        CancellationToken cancellationToken);

    Task<AuctionDto?> GetByIdAsync(long auctionId, long? viewerUserId, CancellationToken cancellationToken);

    Task<AuctionDto> CreateAsync(
        long sellerUserId,
        AuctionInputDto request,
        CancellationToken cancellationToken);

    Task<AuctionDto> UpdateAsync(
        long sellerUserId,
        long auctionId,
        AuctionInputDto request,
        CancellationToken cancellationToken);

    Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuctionDto>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AuctionDto>> GetByBidderAsync(
        long bidderUserId,
        CancellationToken cancellationToken);

    Task<AuctionImageDto> AddImageAsync(
        long sellerUserId,
        long auctionId,
        Stream image,
        CancellationToken cancellationToken);

    Task RemoveImageAsync(long sellerUserId, long auctionId, long imageId, CancellationToken cancellationToken);

    Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken);
}
