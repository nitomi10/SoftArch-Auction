namespace AuctionHouse.Business.Entities;

public sealed class Bid
{
    public long BidId { get; set; }

    public long BuyerUserId { get; set; }

    public long AuctionId { get; set; }

    public decimal Amount { get; set; }

    public DateTime PlacedAt { get; set; }

    public ApplicationUser Buyer { get; set; } = null!;

    public Auction Auction { get; set; } = null!;
}
