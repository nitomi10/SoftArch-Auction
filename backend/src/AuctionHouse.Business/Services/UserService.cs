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

    public Task<UserDto?> GetUserAsync(long userId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<UserDto> UpdateUserAsync(long userId, UserDto user, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task DeleteUserAsync(long userId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<BalanceDto> DepositAsync(long userId, BalanceChangeDto deposit, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<BalanceDto> WithdrawAsync(long userId, BalanceChangeDto withdraw, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}