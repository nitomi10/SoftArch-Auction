namespace AuctionHouse.Api.Database.Entities;

public sealed class Media
{
    public long MediaId { get; set; }

    public long AuctionId { get; set; }

    public required string BlobId { get; set; }

    public Auction Auction { get; set; } = null!;
}
