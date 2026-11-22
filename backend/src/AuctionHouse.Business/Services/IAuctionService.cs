using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

/// <summary>
/// Auction use cases. Everything crossing this boundary is a business entity or a primitive; the
/// presentation layer owns the wire contracts and maps entities to them (including any viewer-relative
/// projection and media URLs).
/// </summary>
public interface IAuctionService
{
    Task<IReadOnlyList<Auction>> SearchAsync(AuctionQuery query, CancellationToken cancellationToken);

    Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken);

    /// <summary>Creates an auction for <paramref name="sellerUserId"/> from the given draft and tag names.</summary>
    Task<Auction> CreateAsync(
        long sellerUserId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken);

    Task<Auction> UpdateAsync(
        long sellerUserId,
        long auctionId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken);

    Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task PrepareForUserDeletionAsync(long userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Auction>> GetBySellerAsync(long sellerUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Auction>> GetByBidderAsync(long bidderUserId, CancellationToken cancellationToken);

    Task<Media> AddImageAsync(
        long sellerUserId,
        long auctionId,
        Stream image,
        CancellationToken cancellationToken);

    Task RemoveImageAsync(long sellerUserId, long auctionId, long imageId, CancellationToken cancellationToken);

    Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken);
}
