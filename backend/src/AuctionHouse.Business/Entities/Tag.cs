namespace AuctionHouse.Business.Entities;

public sealed class Tag
{
    public long TagId { get; set; }

    public required string Name { get; set; }

    public ICollection<AuctionTag> AuctionTags { get; } = [];
}
