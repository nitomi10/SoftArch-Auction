using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface IExternalPaymentRepository
{
    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<ExternalPayment>> GetByUserAsync(
        long userId,
        CancellationToken cancellationToken);

    void Add(ExternalPayment payment);
}
