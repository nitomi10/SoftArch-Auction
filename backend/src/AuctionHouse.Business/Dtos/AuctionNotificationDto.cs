namespace AuctionHouse.Business.Dtos;

public sealed record AuctionNotificationDto(
    string Type,
    long AuctionId,
    object? Data);
