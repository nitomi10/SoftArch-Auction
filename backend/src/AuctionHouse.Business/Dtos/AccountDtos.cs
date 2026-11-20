namespace AuctionHouse.Business.Dtos;

public record RegisterDto(
    string Email,
    string Password,
    string FullName);

public sealed record LoginDto(
    string Email,
    string Password,
    bool RememberMe = false);

public sealed record ChangePasswordDto(
    string OldPassword,
    string NewPassword);

public sealed record UserDto(
    long Id,
    string FullName,
    string Email);

/// <summary>The password is only changed when given.</summary>
public sealed record UpdateProfileDto(
    string FullName,
    string Email,
    string? Password);

public sealed record BalanceDto(
    decimal Available,
    decimal Locked);

public sealed record TransactionDto(
    long Id,
    decimal Amount,
    DateTime Time,
    string Description);

public sealed record BalanceChangeDto(decimal Amount);
