using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;
using Microsoft.AspNetCore.Identity;

namespace AuctionHouse.Business.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAuctionService _auctionService;
    private readonly IExternalPaymentRepository _paymentRepository;
    private readonly TimeProvider _timeProvider;

    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> users,
        IAuctionService auctionService,
        IExternalPaymentRepository paymentRepository,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _users = users;
        _auctionService = auctionService;
        _paymentRepository = paymentRepository;
        _timeProvider = timeProvider;
    }

    public Task<ApplicationUser?> GetUserAsync(long userId, CancellationToken cancellationToken) =>
        _userRepository.GetByIdAsync(userId, cancellationToken);

    public async Task<ApplicationUser> UpdateUserAsync(
        long userId,
        string fullName,
        string email,
        string? password,
        CancellationToken cancellationToken)
    {
        var user = await GetUserAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ValidationException("Enter your name.");

        user.FullName = fullName.Trim();
        user.Email = email.Trim();
        user.UserName = email.Trim();

        if (!string.IsNullOrEmpty(password))
        {
            foreach (var validator in _users.PasswordValidators)
                Check(await validator.ValidateAsync(_users, user, password));

            user.PasswordHash = _users.PasswordHasher.HashPassword(user, password);
            user.SecurityStamp = Guid.NewGuid().ToString();
        }

        Check(await _users.UpdateAsync(user));
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return user;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new ValidationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }

    public async Task DeleteUserAsync(long userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _auctionService.PrepareForUserDeletionAsync(userId, ct);
            Check(await _users.DeleteAsync(user));
        }, cancellationToken);
    }

    public async Task<Balance> GetBalanceAsync(long userId, CancellationToken cancellationToken)
    {
        return await _userRepository.GetBalanceAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");
    }

    public Task<Balance> DepositAsync(long userId, decimal amount, CancellationToken cancellationToken) =>
        TransferAsync(userId, amount, ExternalPaymentType.Deposit, cancellationToken);

    public Task<Balance> WithdrawAsync(long userId, decimal amount, CancellationToken cancellationToken) =>
        TransferAsync(userId, amount, ExternalPaymentType.Withdrawal, cancellationToken);

    public Task<IReadOnlyList<ExternalPayment>> GetTransactionsAsync(long userId, CancellationToken cancellationToken) =>
        _paymentRepository.GetByUserAsync(userId, cancellationToken);

    private async Task<Balance> TransferAsync(
        long userId,
        decimal amount,
        ExternalPaymentType type,
        CancellationToken cancellationToken)
    {
        if (amount < 1 || amount != decimal.Truncate(amount))
            throw new ValidationException("The amount must be a whole HUF amount of at least 1.");

        Balance? updatedBalance = null;
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var availableDelta = type == ExternalPaymentType.Deposit ? amount : -amount;
            if (!await _userRepository.TryAdjustFundsAsync(userId, availableDelta, 0, ct))
            {
                if (await _userRepository.GetByIdAsync(userId, ct) is null)
                    throw new NotFoundException("User not found.");
                throw new ConflictException("The withdrawal exceeds your available balance.");
            }

            _paymentRepository.Add(new ExternalPayment
            {
                UserId = userId,
                Type = type,
                Amount = amount,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime,
            });
            updatedBalance = await _userRepository.GetBalanceAsync(userId, ct)
                ?? throw new NotFoundException("User not found.");
        }, cancellationToken);

        return updatedBalance ?? throw new InvalidOperationException("The balance update did not complete.");
    }
}
