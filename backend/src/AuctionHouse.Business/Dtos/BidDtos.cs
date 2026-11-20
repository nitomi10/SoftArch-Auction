namespace AuctionHouse.Business.Dtos;

public sealed record PlaceBidDto(decimal Amount);

/// <summary>Anonymous bid history entry; <see cref="IsMine"/> is relative to the current user.</summary>
public sealed record BidDto(
    long Id,
    decimal Amount,
    DateTime Time,
    bool IsMine);
