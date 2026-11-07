using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class AuctionService : IAuctionService
{
    public AuctionService(IAuctionRepository auctionRepository, IUnitOfWork unitOfWork)
    {
    }

    public Task<PagedResult<AuctionSummaryDto>> SearchAsync(
        AuctionSearchCriteria criteria,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionDetailsDto?> GetByIdAsync(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionDetailsDto> CreateAsync(
        long sellerUserId,
        CreateAuctionDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<AuctionDetailsDto> UpdateAsync(
        long sellerUserId,
        long auctionId,
        UpdateAuctionDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<AuctionSummaryDto>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
