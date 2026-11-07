using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public sealed class MeController : ControllerBase
{
    public MeController(
        IUserService userService,
        IAuctionService auctionService,
        IBidService bidService)
    {
    }

    [HttpGet]
    public Task<ActionResult<ProfileDto>> GetProfile(CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPut]
    public Task<ActionResult<ProfileDto>> UpdateProfile(
        [FromBody] UpdateProfileDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpDelete]
    public Task<IActionResult> DeleteAccount(CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("balance/deposits")]
    public Task<ActionResult<ProfileDto>> Deposit(
        [FromBody] BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("balance/withdrawals")]
    public Task<ActionResult<ProfileDto>> Withdraw(
        [FromBody] BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("auctions")]
    public Task<ActionResult<IReadOnlyList<AuctionSummaryDto>>> GetMyAuctions(
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("bids")]
    public Task<ActionResult<IReadOnlyList<MyBidDto>>> GetMyBids(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
