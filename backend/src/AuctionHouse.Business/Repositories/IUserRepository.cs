using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface IUserRepository
{
    Task<ApplicationUser?> GetByIdAsync(long userId, CancellationToken cancellationToken);

    Task<Balance?> GetBalanceAsync(long userId, CancellationToken cancellationToken);

    Task<bool> TryAdjustFundsAsync(
        long userId,
        decimal availableDelta,
        decimal lockedDelta,
        CancellationToken cancellationToken);

    void Update(ApplicationUser user);

    void Delete(ApplicationUser user);
}
