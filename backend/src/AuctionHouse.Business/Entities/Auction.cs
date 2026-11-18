namespace AuctionHouse.Business.Entities;

public sealed class Auction
{
    public long AuctionId { get; set; }

    public long SellerUserId { get; set; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public decimal StartingPrice { get; set; }

    public decimal MinIncrement { get; set; }

    public bool Cancellation { get; set; }

    public bool EarlyCompletion { get; set; }

    public ApplicationUser Seller { get; set; } = null!;

    public ICollection<Bid> Bids { get; } = [];

    public ICollection<Media> Media { get; } = [];

    public ICollection<AuctionTag> AuctionTags { get; } = [];
}
