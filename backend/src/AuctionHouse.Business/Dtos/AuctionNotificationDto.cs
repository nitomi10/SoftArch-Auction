namespace AuctionHouse.Business.Dtos;

/// <summary>A server-sent event; <see cref="Type"/> is one of <see cref="AuctionEvents"/>, <see cref="Id"/> the SSE event id.</summary>
public sealed record AuctionNotificationDto(
    long Id,
    string Type,
    long AuctionId);

/// <summary>Server-sent event names the frontend listens to.</summary>
public static class AuctionEvents
{
    public const string Created = "auction.created";
    public const string Updated = "auction.updated";
    public const string Deleted = "auction.deleted";
    public const string BidPlaced = "bid.placed";
    public const string Closed = "auction.closed";
    public const string Cancelled = "auction.cancelled";
}
