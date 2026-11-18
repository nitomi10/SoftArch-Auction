using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me")]
public sealed class MeController : ControllerBase
{
    public MeController(
        IUserService userService,
        IAuctionService auctionService,
        IBidService bidService)
    {
    }

    [HttpGet]
    public Task<ActionResult<UserDto>> GetProfile(CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPut]
    public Task<ActionResult<UserDto>> UpdateProfile(
        [FromBody] UserDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpDelete]
    public Task<IActionResult> DeleteAccount(CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("balance")]
    public Task<ActionResult<BalanceDto>> GetBalance(CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("balance/deposits")]
    public Task<IActionResult> Deposit(
        [FromBody] BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("balance/withdrawals")]
    public Task<IActionResult> Withdraw(
        [FromBody] BalanceChangeDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("transactions")]
    public Task<ActionResult<IReadOnlyList<TransactionDto>>> GetTransactions(
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("auctions")]
    public Task<ActionResult<IReadOnlyList<AuctionDto>>> GetMyAuctions(
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("bids")]
    public Task<ActionResult<IReadOnlyList<AuctionDto>>> GetMyBids(
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
