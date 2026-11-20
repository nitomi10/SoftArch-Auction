namespace AuctionHouse.Business.Dtos;

public enum AuctionStatus
{
    Upcoming,
    Active,
    Closed,
    Cancelled
}

public enum AuctionSort
{
    Ending,
    Newest,
    PriceAsc,
    PriceDesc
}

public enum TagMatchMode
{
    Any,
    All
}

public sealed record AuctionImageDto(long Id, string Url);

public sealed record AuctionDto(
    long Id,
    long SellerId,
    string SellerName,
    string Title,
    string Description,
    decimal StartingPrice,
    decimal BidIncrement,
    decimal CurrentPrice,
    DateTime StartsAt,
    DateTime EndsAt,
    AuctionStatus Status,
    IReadOnlyList<string> Tags,
    IReadOnlyList<AuctionImageDto> Images,
    int BidCount,
    bool IsLeading);

public sealed record AuctionInputDto(
    string Title,
    string Description,
    decimal StartingPrice,
    decimal BidIncrement,
    DateTime StartsAt,
    DateTime EndsAt,
    IReadOnlyList<string> Tags);

/// <summary>Query string of <c>GET /api/auctions</c>; names match the frontend's <c>Filters</c>.</summary>
public sealed class AuctionFilterDto
{
    public string? Q { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public AuctionStatus? Status { get; init; }

    public string[] Tags { get; init; } = [];

    public TagMatchMode TagMode { get; init; } = TagMatchMode.Any;

    /// <summary>Together with <see cref="EndsBefore"/>, selects auctions running within a time window.</summary>
    public DateTime? StartsAfter { get; init; }

    public DateTime? EndsBefore { get; init; }

    public AuctionSort Sort { get; init; } = AuctionSort.Ending;
}

public sealed record ListingSuggestion(string Title, string Description);
