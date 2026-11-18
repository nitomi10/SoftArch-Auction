using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IUserService
{
    Task<ProfileDto?> GetProfileAsync(long userId, CancellationToken cancellationToken);

    Task<ProfileDto> UpdateProfileAsync(
        long userId,
        UpdateProfileDto request,
        CancellationToken cancellationToken);

    Task DeleteAccountAsync(long userId, CancellationToken cancellationToken);

    Task<ProfileDto> DepositAsync(
        long userId,
        BalanceChangeDto request,
        CancellationToken cancellationToken);

    Task<ProfileDto> WithdrawAsync(
        long userId,
        BalanceChangeDto request,
        CancellationToken cancellationToken);
}
