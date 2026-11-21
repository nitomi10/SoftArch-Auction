namespace AuctionHouse.Business.Entities;

/// <summary>A domain event published by the auction event stream; <see cref="Type"/> is one of
/// <see cref="AuctionEvents"/> and <see cref="Id"/> is its monotonic sequence number.</summary>
public sealed record AuctionNotification(
    long Id,
    string Type,
    long AuctionId);

/// <summary>The auction event names the event stream publishes.</summary>
public static class AuctionEvents
{
    public const string Created = "auction.created";
    public const string Updated = "auction.updated";
    public const string Deleted = "auction.deleted";
    public const string BidPlaced = "bid.placed";
    public const string Closed = "auction.closed";
    public const string Cancelled = "auction.cancelled";
}
