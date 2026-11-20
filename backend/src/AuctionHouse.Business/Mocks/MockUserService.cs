using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Mapping;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Identity;

namespace AuctionHouse.Business.Mocks;

public sealed class MockUserService(MockState state, UserManager<ApplicationUser> users, TimeProvider timeProvider)
    : IUserService
{
    public async Task<UserDto?> GetUserAsync(long userId, CancellationToken cancellationToken) =>
        (await users.FindByIdAsync(userId.ToString()))?.ToUserDto();

    public async Task<UserDto> UpdateUserAsync(long userId, UpdateProfileDto request, CancellationToken cancellationToken)
    {
        var user = await Find(userId);
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ValidationException("Enter your name.");
        user.FullName = request.FullName.Trim();
        Check(await users.SetEmailAsync(user, request.Email.Trim()));
        Check(await users.SetUserNameAsync(user, request.Email.Trim()));
        if (!string.IsNullOrEmpty(request.Password))
        {
            // The profile form has no current password, so set the hash after Identity's validators accept it.
            foreach (var validator in users.PasswordValidators)
                Check(await validator.ValidateAsync(users, user, request.Password));
            user.PasswordHash = users.PasswordHasher.HashPassword(user, request.Password);
            Check(await users.UpdateSecurityStampAsync(user));
        }
        return user.ToUserDto();
    }

    public async Task DeleteUserAsync(long userId, CancellationToken cancellationToken)
    {
        var user = await Find(userId);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        lock (state.Gate)
        {
            if (state.Auctions.Any(auction => auction.GetStatus(now) == AuctionStatus.Active
                                              && auction.Bids.Any(bid => bid.BuyerUserId == userId)))
                throw new ConflictException("Your account cannot be deleted while you have bids on active auctions.");
            foreach (var auction in state.Auctions.Where(auction => auction.SellerUserId == userId))
                auction.Cancellation |= auction.GetStatus(now) == AuctionStatus.Active;
            state.Auctions.RemoveAll(auction => auction.SellerUserId == userId && auction.GetStatus(now) == AuctionStatus.Upcoming);
            state.SettleEnded(now);
        }
        Check(await users.DeleteAsync(user));
    }

    public Task<BalanceDto> GetBalanceAsync(long userId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult(state.Balances.GetValueOrDefault(userId, new BalanceDto(0, 0)));
    }

    public Task<BalanceDto> DepositAsync(long userId, BalanceChangeDto deposit, CancellationToken cancellationToken) =>
        Transfer(userId, ExternalPaymentType.Deposit, deposit.Amount);

    public Task<BalanceDto> WithdrawAsync(long userId, BalanceChangeDto withdraw, CancellationToken cancellationToken) =>
        Transfer(userId, ExternalPaymentType.Withdrawal, withdraw.Amount);

    public Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(long userId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult<IReadOnlyList<TransactionDto>>(state.Payments
                .Where(payment => payment.UserId == userId)
                .OrderByDescending(payment => payment.PaymentId)
                .Select(payment => payment.ToTransactionDto())
                .ToList());
    }

    private Task<BalanceDto> Transfer(long userId, ExternalPaymentType type, decimal amount)
    {
        if (amount < 1 || amount != decimal.Truncate(amount))
            throw new ValidationException("The amount must be a whole HUF amount of at least 1.");
        lock (state.Gate)
        {
            var sign = type == ExternalPaymentType.Deposit ? 1 : -1;
            if (state.Balances.GetValueOrDefault(userId, new BalanceDto(0, 0)).Available + sign * amount < 0)
                throw new ConflictException("The withdrawal exceeds your available balance.");
            state.Payments.Add(new ExternalPayment
            {
                PaymentId = state.NextId(),
                UserId = userId,
                Type = type,
                Amount = amount,
                CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
            });
            return Task.FromResult(state.Adjust(userId, sign * amount, 0));
        }
    }

    private async Task<ApplicationUser> Find(long userId) =>
        await users.FindByIdAsync(userId.ToString()) ?? throw new NotFoundException("User not found.");

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new ValidationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
