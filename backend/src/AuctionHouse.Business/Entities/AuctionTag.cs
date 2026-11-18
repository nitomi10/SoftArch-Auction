namespace AuctionHouse.Business.Entities;

public sealed class AuctionTag
{
    public long AuctionId { get; set; }

    public long TagId { get; set; }

    public Auction Auction { get; set; } = null!;

    public Tag Tag { get; set; } = null!;
}
