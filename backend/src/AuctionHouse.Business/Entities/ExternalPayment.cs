namespace AuctionHouse.Business.Entities;

public sealed class ExternalPayment
{
    public long PaymentId { get; set; }

    public long UserId { get; set; }

    public ExternalPaymentType Type { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}

public enum ExternalPaymentType
{
    Deposit,
    Withdrawal
}
