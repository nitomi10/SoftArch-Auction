namespace AuctionHouse.Business.Entities;

/// <summary>How a <see cref="AuctionQuery"/> matches an auction's tags.</summary>
public enum TagMatchMode
{
    Any,
    All
}

/// <summary>Ordering applied to a <see cref="AuctionQuery"/> result.</summary>
public enum AuctionSort
{
    Ending,
    Newest,
    PriceAsc,
    PriceDesc
}

/// <summary>
/// Business-level search criteria for auctions. The presentation layer builds this from whatever
/// request shape it receives; the business layer never sees the HTTP query string.
/// </summary>
public sealed record AuctionQuery
{
    public string? Text { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public AuctionStatus? Status { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public TagMatchMode TagMode { get; init; } = TagMatchMode.Any;

    public DateTime? StartsAfter { get; init; }

    public DateTime? EndsBefore { get; init; }

    public AuctionSort Sort { get; init; } = AuctionSort.Ending;
}
