using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class UserService : IUserService
{
    public UserService(
        IUserRepository userRepository,
        IAuctionRepository auctionRepository,
        IBidRepository bidRepository,
        IUnitOfWork unitOfWork)
    {
    }

    public Task<ProfileDto?> GetProfileAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProfileDto> UpdateProfileAsync(
        long userId,
        UpdateProfileDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DeleteAccountAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProfileDto> DepositAsync(
        long userId,
        BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProfileDto> WithdrawAsync(
        long userId,
        BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
