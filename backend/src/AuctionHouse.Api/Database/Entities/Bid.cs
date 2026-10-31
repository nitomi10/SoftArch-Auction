namespace AuctionHouse.Api.Database.Entities;

public sealed class Bid
{
    public long BidId { get; set; }

    public long BuyerUserId { get; set; }

    public long AuctionId { get; set; }

    public decimal Amount { get; set; }

    public User Buyer { get; set; } = null!;

    public Auction Auction { get; set; } = null!;
}
