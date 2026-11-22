using AuctionHouse.Business.Entities;

namespace AuctionHouse.Api.Dtos;

public sealed record AuctionImageDto(long Id, string Url);

public sealed record ListingSuggestionDto(string Title, string Description, IReadOnlyList<string> Tags);

/// <summary>Server-sent event payload; <see cref="Type"/> is the event name and <see cref="Id"/> its SSE id.</summary>
public sealed record AuctionNotificationDto(
    long Id,
    string Type,
    long AuctionId);

public sealed record AuctionDto(
    long Id,
    long? SellerId,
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

// Nullable so blank text reaches the service, which checks 404, 403 and 409 before validating.
public sealed record AuctionInputDto(
    string? Title,
    string? Description,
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
