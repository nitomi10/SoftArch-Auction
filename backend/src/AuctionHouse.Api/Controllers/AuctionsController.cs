using AuctionHouse.Api.Requests;
using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/auctions")]
public sealed class AuctionsController : ControllerBase
{
    public AuctionsController(IAuctionService auctionService, IBidService bidService)
    {
    }

    [HttpGet]
    [AllowAnonymous]
    public Task<ActionResult<PagedResult<AuctionSummaryDto>>> Search(
        [FromQuery] AuctionSearchCriteria criteria,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost]
    [Authorize]
    [Consumes("multipart/form-data")]
    public Task<ActionResult<AuctionDetailsDto>> Create(
        [FromForm] CreateAuctionRequest request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("{auctionId:long}")]
    [AllowAnonymous]
    public Task<ActionResult<AuctionDetailsDto>> GetById(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPut("{auctionId:long}")]
    [Authorize]
    public Task<ActionResult<AuctionDetailsDto>> Update(
        long auctionId,
        [FromBody] UpdateAuctionDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpDelete("{auctionId:long}")]
    [Authorize]
    public Task<IActionResult> Delete(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/terminate")]
    [Authorize]
    public Task<IActionResult> Terminate(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/close")]
    [Authorize]
    public Task<IActionResult> CloseEarly(long auctionId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/bids")]
    [Authorize]
    public Task<ActionResult<BidDto>> PlaceBid(
        long auctionId,
        [FromBody] PlaceBidDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("{auctionId:long}/bids")]
    [AllowAnonymous]
    public Task<ActionResult<IReadOnlyList<BidHistoryItemDto>>> GetBidHistory(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
