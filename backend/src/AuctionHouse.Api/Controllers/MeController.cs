using System.Security.Claims;
using AuctionHouse.Business.Dtos;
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
    IAuctionService auctionService) : ControllerBase
{
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>401 when the session outlived the account, so clients treat it as signed out.</summary>
    [HttpGet]
    public async Task<ActionResult<UserDto>> GetProfile(CancellationToken cancellationToken) =>
        await userService.GetUserAsync(UserId, cancellationToken) is { } user ? Ok(user) : Unauthorized();

    [HttpPut]
    public async Task<ActionResult<UserDto>> UpdateProfile(
        UpdateProfileDto request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateUserAsync(UserId, request, cancellationToken));

    [HttpDelete]
    public async Task<IActionResult> DeleteAccount(CancellationToken cancellationToken)
    {
        await userService.DeleteUserAsync(UserId, cancellationToken);
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return NoContent();
    }

    [HttpGet("balance")]
    public async Task<ActionResult<BalanceDto>> GetBalance(CancellationToken cancellationToken) =>
        Ok(await userService.GetBalanceAsync(UserId, cancellationToken));

    [HttpPost("balance/deposits")]
    public async Task<ActionResult<BalanceDto>> Deposit(
        BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        Ok(await userService.DepositAsync(UserId, request, cancellationToken));

    [HttpPost("balance/withdrawals")]
    public async Task<ActionResult<BalanceDto>> Withdraw(
        BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        Ok(await userService.WithdrawAsync(UserId, request, cancellationToken));

    [HttpGet("transactions")]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> GetTransactions(
        CancellationToken cancellationToken) =>
        Ok(await userService.GetTransactionsAsync(UserId, cancellationToken));

    [HttpGet("auctions")]
    public async Task<ActionResult<IReadOnlyList<AuctionDto>>> GetMyAuctions(
        CancellationToken cancellationToken) =>
        Ok(await auctionService.GetBySellerAsync(UserId, cancellationToken));

    [HttpGet("bids")]
    public async Task<ActionResult<IReadOnlyList<AuctionDto>>> GetMyBids(
        CancellationToken cancellationToken) =>
        Ok(await auctionService.GetByBidderAsync(UserId, cancellationToken));
}
