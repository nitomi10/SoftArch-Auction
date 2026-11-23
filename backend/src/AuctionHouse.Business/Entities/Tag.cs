namespace AuctionHouse.Business.Entities;

public sealed class Tag
{
    public long TagId { get; set; }

    public required string Name { get; set; }

    public string NormalizedName { get; set; } = string.Empty;

    public ICollection<AuctionTag> AuctionTags { get; } = [];
}
