using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

public interface IUserService
{
    Task<ApplicationUser?> GetUserAsync(long userId, CancellationToken cancellationToken);

    /// <summary><paramref name="password"/> is only changed when non-null.</summary>
    Task<ApplicationUser> UpdateUserAsync(
        long userId,
        string fullName,
        string email,
        string? password,
        CancellationToken cancellationToken);

    Task DeleteUserAsync(long userId, CancellationToken cancellationToken);

    Task<Balance> GetBalanceAsync(long userId, CancellationToken cancellationToken);

    Task<Balance> DepositAsync(long userId, decimal amount, CancellationToken cancellationToken);

    Task<Balance> WithdrawAsync(long userId, decimal amount, CancellationToken cancellationToken);

    Task<IReadOnlyList<ExternalPayment>> GetTransactionsAsync(long userId, CancellationToken cancellationToken);
}
