using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IAuctionService
{
    Task<PagedResult<AuctionSummaryDto>> SearchAsync(
        AuctionSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<AuctionDetailsDto?> GetByIdAsync(long auctionId, CancellationToken cancellationToken);

    Task<AuctionDetailsDto> CreateAsync(
        long sellerUserId,
        CreateAuctionDto request,
        CancellationToken cancellationToken);

    Task<AuctionDetailsDto> UpdateAsync(
        long sellerUserId,
        long auctionId,
        UpdateAuctionDto request,
        CancellationToken cancellationToken);

    Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuctionSummaryDto>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken);

    Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken);
}
