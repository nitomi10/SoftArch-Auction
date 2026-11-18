namespace AuctionHouse.Business.Dtos;

public sealed record PlaceBidDto(decimal Amount);

public sealed record BidItemDto(
    long Id,
    decimal Amount,
    DateTime Time,
    bool IsMine);

public sealed record BidDto(
    long BidId,
    long AuctionId,
    long BuyerUserId,
    decimal Amount);

public sealed record BidHistoryItemDto(
    decimal Amount,
    DateTime PlacedAt);

public sealed record MyBidDto(
    long AuctionId,
    string AuctionName,
    decimal Amount,
    DateTime EndDate,
    bool IsAuctionActive);
