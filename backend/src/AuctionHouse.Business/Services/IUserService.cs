using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IUserService
{
    Task<UserDto?> GetUserAsync(long userId, CancellationToken cancellationToken);

    Task<UserDto> UpdateUserAsync(
        long userId,
        UpdateProfileDto user,
        CancellationToken cancellationToken);

    Task DeleteUserAsync(long userId, CancellationToken cancellationToken);

    Task<BalanceDto> GetBalanceAsync(long userId, CancellationToken cancellationToken);

    Task<BalanceDto> DepositAsync(
        long userId,
        BalanceChangeDto deposit,
        CancellationToken cancellationToken);

    Task<BalanceDto> WithdrawAsync(
        long userId,
        BalanceChangeDto withdraw,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(long userId, CancellationToken cancellationToken);
}
