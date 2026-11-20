using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Mapping;

public static class UserMappingExtensions
{
    public static UserDto ToUserDto(this ApplicationUser user) => new(user.Id, user.FullName, user.Email!);

    public static BalanceDto ToBalanceDto(this ApplicationUser user) => new(user.Balance, user.Hold);

    /// <summary>Withdrawals are reported as negative amounts.</summary>
    public static TransactionDto ToTransactionDto(this ExternalPayment payment) =>
        payment.Type == ExternalPaymentType.Withdrawal
            ? new(payment.PaymentId, -payment.Amount, payment.CreatedAt, "Withdrawal")
            : new(payment.PaymentId, payment.Amount, payment.CreatedAt, "Deposit");
}
