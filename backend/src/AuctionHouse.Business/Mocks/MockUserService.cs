using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Identity;

namespace AuctionHouse.Business.Mocks;

public sealed class MockUserService(MockState state, UserManager<ApplicationUser> users, TimeProvider timeProvider)
    : IUserService
{
    public Task<ApplicationUser?> GetUserAsync(long userId, CancellationToken cancellationToken) =>
        users.FindByIdAsync(userId.ToString());

    public async Task<ApplicationUser> UpdateUserAsync(
        long userId,
        string fullName,
        string email,
        string? password,
        CancellationToken cancellationToken)
    {
        var user = await Find(userId);
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ValidationException("Enter your name.");
        user.FullName = fullName.Trim();
        Check(await users.SetEmailAsync(user, email.Trim()));
        Check(await users.SetUserNameAsync(user, email.Trim()));
        if (!string.IsNullOrEmpty(password))
        {
            // The profile form has no current password, so set the hash after Identity's validators accept it.
            foreach (var validator in users.PasswordValidators)
                Check(await validator.ValidateAsync(users, user, password));
            user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
            Check(await users.UpdateSecurityStampAsync(user));
        }
        return user;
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

    public Task<Balance> GetBalanceAsync(long userId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult(state.Balances.GetValueOrDefault(userId, new Balance(0, 0)));
    }

    public Task<Balance> DepositAsync(long userId, decimal amount, CancellationToken cancellationToken) =>
        Transfer(userId, ExternalPaymentType.Deposit, amount);

    public Task<Balance> WithdrawAsync(long userId, decimal amount, CancellationToken cancellationToken) =>
        Transfer(userId, ExternalPaymentType.Withdrawal, amount);

    public Task<IReadOnlyList<ExternalPayment>> GetTransactionsAsync(long userId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult<IReadOnlyList<ExternalPayment>>(state.Payments
                .Where(payment => payment.UserId == userId)
                .OrderByDescending(payment => payment.PaymentId)
                .ToList());
    }

    private Task<Balance> Transfer(long userId, ExternalPaymentType type, decimal amount)
    {
        if (amount < 1 || amount != decimal.Truncate(amount))
            throw new ValidationException("The amount must be a whole HUF amount of at least 1.");
        lock (state.Gate)
        {
            var sign = type == ExternalPaymentType.Deposit ? 1 : -1;
            if (state.Balances.GetValueOrDefault(userId, new Balance(0, 0)).Available + sign * amount < 0)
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
