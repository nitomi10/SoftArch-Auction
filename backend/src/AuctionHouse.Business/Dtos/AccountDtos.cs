namespace AuctionHouse.Business.Dtos;

public sealed record ProfileDto(
    long UserId,
    string FullName,
    string Email,
    decimal Balance,
    decimal Hold);

public sealed record UpdateProfileDto(
    string FullName,
    string Email);

public sealed record BalanceChangeDto(decimal Amount);
