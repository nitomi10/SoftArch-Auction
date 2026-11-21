using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class UserService : IUserService
{
    public UserService(
        IUserRepository userRepository,
        IAuctionRepository auctionRepository,
        IBidRepository bidRepository,
        IExternalPaymentRepository paymentRepository,
        IUnitOfWork unitOfWork)
    {
    }

    public Task<ApplicationUser?> GetUserAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ApplicationUser> UpdateUserAsync(
        long userId,
        string fullName,
        string email,
        string? password,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DeleteUserAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Balance> GetBalanceAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Balance> DepositAsync(long userId, decimal amount, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Balance> WithdrawAsync(long userId, decimal amount, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<ExternalPayment>> GetTransactionsAsync(long userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
