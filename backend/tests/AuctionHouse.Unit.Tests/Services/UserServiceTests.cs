using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace AuctionHouse.Unit.Tests.Services;

public sealed class UserServiceTests
{
    private const long UserId = 42;
    private static readonly DateTimeOffset FixedTime = new(2025, 2, 3, 4, 5, 6, TimeSpan.Zero);

    [Fact]
    public async Task GetUserAsync_DelegatesToRepository()
    {
        var fixture = new Fixture();
        var user = new ApplicationUser { Id = UserId };
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);

        var result = await fixture.Service.GetUserAsync(UserId, CancellationToken.None);

        Assert.Same(user, result);
        await fixture.UserRepository.Received(1).GetByIdAsync(UserId, CancellationToken.None);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenUserDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.UpdateUserAsync(UserId, "Name", "name@example.com", null, CancellationToken.None));

        await fixture.Users.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
        await fixture.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t ")]
    public async Task UpdateUserAsync_WhenFullNameIsBlank_ThrowsValidation(string fullName)
    {
        var fixture = new Fixture();
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(new ApplicationUser { Id = UserId });

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.UpdateUserAsync(UserId, fullName, "name@example.com", null, CancellationToken.None));

        await fixture.Users.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
        fixture.UserRepository.DidNotReceive().Update(Arg.Any<ApplicationUser>());
        await fixture.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateUserAsync_WithoutPassword_UpdatesTrimmedProfileAndSaves()
    {
        var fixture = new Fixture();
        var user = new ApplicationUser { Id = UserId, PasswordHash = "existing-hash" };
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);
        fixture.Users.UpdateAsync(user).Returns(IdentityResult.Success);

        var result = await fixture.Service.UpdateUserAsync(
            UserId, "  Full Name  ", "  name@example.com  ", null, CancellationToken.None);

        Assert.Same(user, result);
        Assert.Equal("Full Name", user.FullName);
        Assert.Equal("name@example.com", user.Email);
        Assert.Equal("name@example.com", user.UserName);
        Assert.Equal("existing-hash", user.PasswordHash);
        await fixture.Users.Received(1).UpdateAsync(user);
        fixture.UserRepository.Received(1).Update(user);
        await fixture.UnitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task UpdateUserAsync_WithPasswordValidatesAndHashesPassword()
    {
        var validator = Substitute.For<IPasswordValidator<ApplicationUser>>();
        var passwordHasher = Substitute.For<IPasswordHasher<ApplicationUser>>();
        var fixture = new Fixture([validator], passwordHasher);
        var user = new ApplicationUser { Id = UserId, SecurityStamp = "old-stamp" };
        validator.ValidateAsync(fixture.Users, user, "new-password").Returns(IdentityResult.Success);
        passwordHasher.HashPassword(user, "new-password").Returns("new-hash");
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);
        fixture.Users.UpdateAsync(user).Returns(IdentityResult.Success);

        await fixture.Service.UpdateUserAsync(
            UserId, "Full Name", "name@example.com", "new-password", CancellationToken.None);

        await validator.Received(1).ValidateAsync(fixture.Users, user, "new-password");
        Assert.Equal("new-hash", user.PasswordHash);
        Assert.NotEqual("old-stamp", user.SecurityStamp);
        fixture.UserRepository.Received(1).Update(user);
        await fixture.UnitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task UpdateUserAsync_WhenPasswordValidationFails_DoesNotSave()
    {
        var validator = Substitute.For<IPasswordValidator<ApplicationUser>>();
        var fixture = new Fixture([validator]);
        var user = new ApplicationUser { Id = UserId };
        validator.ValidateAsync(fixture.Users, user, "weak").Returns(
            IdentityResult.Failed(new IdentityError { Description = "Password is too weak." }));
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.UpdateUserAsync(UserId, "Full Name", "name@example.com", "weak", CancellationToken.None));

        Assert.Equal("Password is too weak.", exception.Message);
        await fixture.Users.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
        fixture.UserRepository.DidNotReceive().Update(Arg.Any<ApplicationUser>());
        await fixture.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateUserAsync_WhenIdentityUpdateFails_DoesNotSave()
    {
        var fixture = new Fixture();
        var user = new ApplicationUser { Id = UserId };
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);
        fixture.Users.UpdateAsync(user).Returns(
            IdentityResult.Failed(new IdentityError { Description = "Update failed." }));

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.UpdateUserAsync(UserId, "Full Name", "name@example.com", null, CancellationToken.None));

        Assert.Equal("Update failed.", exception.Message);
        fixture.UserRepository.DidNotReceive().Update(Arg.Any<ApplicationUser>());
        await fixture.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteUserAsync_WhenUserDoesNotExist_ThrowsNotFoundWithoutTransaction()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.DeleteUserAsync(UserId, CancellationToken.None));

        await fixture.UnitOfWork.DidNotReceive().ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteUserAsync_PreparesAuctionsBeforeDeletingUserInTransaction()
    {
        var fixture = new Fixture();
        var user = new ApplicationUser { Id = UserId };
        var calls = new List<string>();
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);
        fixture.AuctionService.PrepareForUserDeletionAsync(UserId, CancellationToken.None)
            .Returns(_ =>
            {
                calls.Add("prepare");
                return Task.CompletedTask;
            });
        fixture.Users.DeleteAsync(user).Returns(_ =>
        {
            calls.Add("delete");
            return Task.FromResult(IdentityResult.Success);
        });

        await fixture.Service.DeleteUserAsync(UserId, CancellationToken.None);

        Assert.Equal(new[] { "prepare", "delete" }, calls);
        await fixture.UnitOfWork.Received(1).ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(), CancellationToken.None);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenIdentityDeleteFails_ThrowsValidation()
    {
        var fixture = new Fixture();
        var user = new ApplicationUser { Id = UserId };
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns(user);
        fixture.Users.DeleteAsync(user).Returns(
            IdentityResult.Failed(new IdentityError { Description = "Delete failed." }));

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.DeleteUserAsync(UserId, CancellationToken.None));

        Assert.Equal("Delete failed.", exception.Message);
        await fixture.AuctionService.Received(1).PrepareForUserDeletionAsync(UserId, CancellationToken.None);
    }

    [Fact]
    public async Task GetBalanceAsync_WhenBalanceExists_ReturnsBalance()
    {
        var fixture = new Fixture();
        var balance = new Balance(125, 25);
        fixture.UserRepository.GetBalanceAsync(UserId, CancellationToken.None).Returns(balance);

        var result = await fixture.Service.GetBalanceAsync(UserId, CancellationToken.None);

        Assert.Equal(balance, result);
    }

    [Fact]
    public async Task GetBalanceAsync_WhenBalanceDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.GetBalanceAsync(UserId, CancellationToken.None));
    }

    [Fact]
    public async Task DepositAsync_AdjustsFundsAndRecordsDeposit()
    {
        var fixture = new Fixture();
        var balance = new Balance(150, 20);
        fixture.UserRepository.TryAdjustFundsAsync(UserId, 25, 0, CancellationToken.None).Returns(true);
        fixture.UserRepository.GetBalanceAsync(UserId, CancellationToken.None).Returns(balance);
        ExternalPayment? addedPayment = null;
        fixture.PaymentRepository.When(repository => repository.Add(Arg.Any<ExternalPayment>()))
            .Do(call => addedPayment = call.Arg<ExternalPayment>());

        var result = await fixture.Service.DepositAsync(UserId, 25, CancellationToken.None);

        Assert.Equal(balance, result);
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(UserId, 25, 0, CancellationToken.None);
        var payment = Assert.IsType<ExternalPayment>(addedPayment);
        Assert.Equal(UserId, payment.UserId);
        Assert.Equal(ExternalPaymentType.Deposit, payment.Type);
        Assert.Equal(25, payment.Amount);
        Assert.Equal(FixedTime.UtcDateTime, payment.CreatedAt);
    }

    [Fact]
    public async Task WithdrawAsync_AdjustsFundsAndRecordsWithdrawal()
    {
        var fixture = new Fixture();
        var balance = new Balance(75, 20);
        fixture.UserRepository.TryAdjustFundsAsync(UserId, -25, 0, CancellationToken.None).Returns(true);
        fixture.UserRepository.GetBalanceAsync(UserId, CancellationToken.None).Returns(balance);
        ExternalPayment? addedPayment = null;
        fixture.PaymentRepository.When(repository => repository.Add(Arg.Any<ExternalPayment>()))
            .Do(call => addedPayment = call.Arg<ExternalPayment>());

        var result = await fixture.Service.WithdrawAsync(UserId, 25, CancellationToken.None);

        Assert.Equal(balance, result);
        await fixture.UserRepository.Received(1).TryAdjustFundsAsync(UserId, -25, 0, CancellationToken.None);
        var payment = Assert.IsType<ExternalPayment>(addedPayment);
        Assert.Equal(ExternalPaymentType.Withdrawal, payment.Type);
        Assert.Equal(25, payment.Amount);
        Assert.Equal(FixedTime.UtcDateTime, payment.CreatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    public async Task TransferAsync_WhenAmountIsInvalid_ThrowsWithoutTransaction(decimal amount)
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Service.DepositAsync(UserId, amount, CancellationToken.None));

        await fixture.UnitOfWork.DidNotReceive().ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>());
        fixture.PaymentRepository.DidNotReceive().Add(Arg.Any<ExternalPayment>());
    }

    [Fact]
    public async Task WithdrawAsync_WhenFundsCannotBeAdjustedForMissingUser_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.UserRepository.TryAdjustFundsAsync(UserId, -10, 0, CancellationToken.None).Returns(false);
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None).Returns((ApplicationUser?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.WithdrawAsync(UserId, 10, CancellationToken.None));

        fixture.PaymentRepository.DidNotReceive().Add(Arg.Any<ExternalPayment>());
    }

    [Fact]
    public async Task WithdrawAsync_WhenFundsAreInsufficient_ThrowsConflict()
    {
        var fixture = new Fixture();
        fixture.UserRepository.TryAdjustFundsAsync(UserId, -10, 0, CancellationToken.None).Returns(false);
        fixture.UserRepository.GetByIdAsync(UserId, CancellationToken.None)
            .Returns(new ApplicationUser { Id = UserId });

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.WithdrawAsync(UserId, 10, CancellationToken.None));

        fixture.PaymentRepository.DidNotReceive().Add(Arg.Any<ExternalPayment>());
    }

    [Fact]
    public async Task DepositAsync_WhenUpdatedBalanceIsMissing_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.UserRepository.TryAdjustFundsAsync(UserId, 10, 0, CancellationToken.None).Returns(true);
        fixture.UserRepository.GetBalanceAsync(UserId, CancellationToken.None).Returns((Balance?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.DepositAsync(UserId, 10, CancellationToken.None));

        fixture.PaymentRepository.Received(1).Add(Arg.Is<ExternalPayment>(payment => payment.Amount == 10));
    }

    [Fact]
    public async Task GetTransactionsAsync_DelegatesToPaymentRepository()
    {
        var fixture = new Fixture();
        IReadOnlyList<ExternalPayment> payments = [new ExternalPayment { UserId = UserId }];
        fixture.PaymentRepository.GetByUserAsync(UserId, CancellationToken.None).Returns(payments);

        var result = await fixture.Service.GetTransactionsAsync(UserId, CancellationToken.None);

        Assert.Same(payments, result);
        await fixture.PaymentRepository.Received(1).GetByUserAsync(UserId, CancellationToken.None);
    }

    private sealed class Fixture
    {
        public IUserRepository UserRepository { get; } = Substitute.For<IUserRepository>();
        public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();
        public UserManager<ApplicationUser> Users { get; }
        public IAuctionService AuctionService { get; } = Substitute.For<IAuctionService>();
        public IExternalPaymentRepository PaymentRepository { get; } =
            Substitute.For<IExternalPaymentRepository>();
        public UserService Service { get; }

        public Fixture(
            IList<IPasswordValidator<ApplicationUser>>? passwordValidators = null,
            IPasswordHasher<ApplicationUser>? passwordHasher = null)
        {
            Users = Substitute.For<UserManager<ApplicationUser>>(
                Substitute.For<IUserStore<ApplicationUser>>(),
                Options.Create(new IdentityOptions()),
                passwordHasher ?? new PasswordHasher<ApplicationUser>(),
                Array.Empty<IUserValidator<ApplicationUser>>(),
                passwordValidators ?? new List<IPasswordValidator<ApplicationUser>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                Substitute.For<IServiceProvider>(),
                NullLogger<UserManager<ApplicationUser>>.Instance);

            var timeProvider = Substitute.For<TimeProvider>();
            timeProvider.GetUtcNow().Returns(FixedTime);

            UnitOfWork.ExecuteInTransactionAsync(
                    Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var operation = call.ArgAt<Func<CancellationToken, Task>>(0);
                    var cancellationToken = call.ArgAt<CancellationToken>(1);
                    return operation(cancellationToken);
                });

            Service = new UserService(UserRepository, UnitOfWork, Users, AuctionService, PaymentRepository, timeProvider);
        }
    }
}
