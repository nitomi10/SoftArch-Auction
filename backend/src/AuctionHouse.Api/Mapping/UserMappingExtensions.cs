using AuctionHouse.Api.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Api.Mapping;

/// <summary>Maps user-domain entities to the wire contracts the frontend expects.</summary>
public static class UserMappingExtensions
{
    public static UserDto ToDto(this ApplicationUser user) => new(user.Id, user.FullName, user.Email!);

    public static BalanceDto ToDto(this Balance balance) => new(balance.Available, balance.Locked);

    /// <summary>Withdrawals are reported as negative amounts.</summary>
    public static TransactionDto ToDto(this ExternalPayment payment) =>
        payment.Type == ExternalPaymentType.Withdrawal
            ? new(payment.PaymentId, -payment.Amount, payment.CreatedAt, "Withdrawal")
            : new(payment.PaymentId, payment.Amount, payment.CreatedAt, "Deposit");
}
