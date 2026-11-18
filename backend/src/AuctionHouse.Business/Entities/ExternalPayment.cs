namespace AuctionHouse.Business.Entities;

public sealed class ExternalPayment
{
    public long PaymentId { get; set; }

    public long UserId { get; set; }

    public required string Type { get; set; } // DEPOSIT or WITHDRAWAL

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
