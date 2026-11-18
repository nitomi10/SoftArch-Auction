namespace AuctionHouse.Business.Dtos;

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
    string Status,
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

public sealed record AuctionSummaryDto(
    long AuctionId,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    decimal StartingPrice,
    decimal MinIncrement,
    decimal? LastBid,
    bool IsActive,
    IReadOnlyList<long> MediaIds);

public sealed record AuctionDetailsDto(
    long AuctionId,
    long SellerUserId,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    decimal StartingPrice,
    decimal MinIncrement,
    decimal? LastBid,
    bool IsActive,
    IReadOnlyList<long> MediaIds);

public sealed record CreateAuctionDto(
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    decimal StartingPrice,
    decimal MinIncrement,
    IReadOnlyList<Stream> Images,
    bool UseAi);

public sealed record ListingSuggestion(string Title, string Description);

public sealed record UpdateAuctionDto(
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    decimal StartingPrice,
    decimal MinIncrement);

public sealed class AuctionSearchCriteria
{
    public string? SearchTerm { get; init; }

    public decimal? MinimumPrice { get; init; }

    public decimal? MaximumPrice { get; init; }

    public DateTime? StartsAfter { get; init; }

    public DateTime? EndsBefore { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public TagMatchMode TagMatch { get; init; } = TagMatchMode.Any;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}

public enum TagMatchMode
{
    Any,
    All
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
