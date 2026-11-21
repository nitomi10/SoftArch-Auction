using System.Security.Claims;
using AuctionHouse.Api.Dtos;
using AuctionHouse.Api.Mapping;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me")]
public sealed class MeController(
    IUserService userService,
    IAuctionService auctionService,
    TimeProvider timeProvider) : ControllerBase
{
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Images are stored inline (data URIs), so the blob id already is the URL.</summary>
    private static string ImageUrl(string blobId) => blobId;

    private AuctionDto ToDto(Business.Entities.Auction auction) => auction.ToDto(UserId, Now, ImageUrl);

    /// <summary>401 when the session outlived the account, so clients treat it as signed out.</summary>
    [HttpGet]
    public async Task<ActionResult<UserDto>> GetProfile(CancellationToken cancellationToken) =>
        await userService.GetUserAsync(UserId, cancellationToken) is { } user ? Ok(user.ToDto()) : Unauthorized();

    [HttpPut]
    public async Task<ActionResult<UserDto>> UpdateProfile(
        UpdateProfileDto request,
        CancellationToken cancellationToken)
    {
        var user = await userService.UpdateUserAsync(
            UserId, request.FullName, request.Email, request.Password, cancellationToken);
        return Ok(user.ToDto());
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAccount(CancellationToken cancellationToken)
    {
        await userService.DeleteUserAsync(UserId, cancellationToken);
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return NoContent();
    }

    [HttpGet("balance")]
    public async Task<ActionResult<BalanceDto>> GetBalance(CancellationToken cancellationToken) =>
        Ok((await userService.GetBalanceAsync(UserId, cancellationToken)).ToDto());

    [HttpPost("balance/deposits")]
    public async Task<ActionResult<BalanceDto>> Deposit(
        BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        Ok((await userService.DepositAsync(UserId, request.Amount, cancellationToken)).ToDto());

    [HttpPost("balance/withdrawals")]
    public async Task<ActionResult<BalanceDto>> Withdraw(
        BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        Ok((await userService.WithdrawAsync(UserId, request.Amount, cancellationToken)).ToDto());

    [HttpGet("transactions")]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> GetTransactions(
        CancellationToken cancellationToken)
    {
        var payments = await userService.GetTransactionsAsync(UserId, cancellationToken);
        return Ok(payments.Select(payment => payment.ToDto()).ToList());
    }

    [HttpGet("auctions")]
    public async Task<ActionResult<IReadOnlyList<AuctionDto>>> GetMyAuctions(
        CancellationToken cancellationToken)
    {
        var auctions = await auctionService.GetBySellerAsync(UserId, cancellationToken);
        return Ok(auctions.Select(ToDto).ToList());
    }

    [HttpGet("bids")]
    public async Task<ActionResult<IReadOnlyList<AuctionDto>>> GetMyBids(
        CancellationToken cancellationToken)
    {
        var auctions = await auctionService.GetByBidderAsync(UserId, cancellationToken);
        return Ok(auctions.Select(ToDto).ToList());
    }
}
