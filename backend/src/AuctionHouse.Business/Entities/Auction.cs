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

    public DateTime? SettledAt { get; set; }

    public ApplicationUser Seller { get; set; } = null!;

    public ICollection<Bid> Bids { get; } = [];

    public ICollection<Media> Media { get; } = [];

    public ICollection<AuctionTag> AuctionTags { get; } = [];

    /// <summary>The highest bid, or <c>null</c> when there are none. Requires <see cref="Bids"/> to be loaded.</summary>
    public Bid? Leader => Bids.MaxBy(bid => bid.Amount);

    /// <summary>The current price: the leading bid, or the starting price when there are no bids.</summary>
    public decimal CurrentPrice => Leader?.Amount ?? StartingPrice;

    /// <summary>The lifecycle state at <paramref name="now"/>, derived from the dates and flags.</summary>
    public AuctionStatus GetStatus(DateTime now) =>
        Cancellation ? AuctionStatus.Cancelled
        : EarlyCompletion || EndDate <= now ? AuctionStatus.Closed
        : StartDate > now ? AuctionStatus.Upcoming
        : AuctionStatus.Active;
}
