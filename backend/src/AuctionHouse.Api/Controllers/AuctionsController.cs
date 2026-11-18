using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/auctions")]
public sealed class AuctionsController : ControllerBase
{
    public AuctionsController(
        IAuctionService auctionService,
        IBidService bidService,
        IAuctionEventStream eventStream)
    {
    }

    [HttpGet]
    [AllowAnonymous]
    public Task<ActionResult<IReadOnlyList<AuctionDto>>> Search(
        [FromQuery] AuctionSearchCriteria criteria,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost]
    [Authorize]
    public Task<ActionResult<AuctionDto>> Create(
        [FromBody] AuctionInputDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("{auctionId:long}")]
    [AllowAnonymous]
    public Task<ActionResult<AuctionDto>> GetById(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPut("{auctionId:long}")]
    [Authorize]
    public Task<ActionResult<AuctionDto>> Update(
        long auctionId,
        [FromBody] AuctionInputDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpDelete("{auctionId:long}")]
    [Authorize]
    public Task<IActionResult> Delete(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/cancel")]
    [Authorize]
    public Task<IActionResult> Cancel(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/close")]
    [Authorize]
    public Task<IActionResult> Close(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/bids")]
    [Authorize]
    public Task<ActionResult<BidItemDto>> PlaceBid(
        long auctionId,
        [FromBody] PlaceBidDto request,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("{auctionId:long}/bids")]
    [AllowAnonymous]
    public Task<ActionResult<IReadOnlyList<BidItemDto>>> GetBidHistory(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("{auctionId:long}/images")]
    [Authorize]
    public Task<ActionResult<AuctionImageDto>> UploadImage(
        long auctionId,
        IFormFile file,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpDelete("{auctionId:long}/images/{imageId:long}")]
    [Authorize]
    public Task<IActionResult> RemoveImage(
        long auctionId,
        long imageId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpPost("ai-suggestions")]
    [Authorize]
    public Task<ActionResult<ListingSuggestion>> Suggest(
        [FromForm] List<IFormFile> files,
        [FromServices] IAiDescriptionGenerator? generator,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("events")]
    [AllowAnonymous]
    [Produces("text/event-stream")]
    public Task SubscribeAll(
        [FromQuery] AuctionSearchCriteria criteria,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    [HttpGet("{auctionId:long}/events")]
    [AllowAnonymous]
    [Produces("text/event-stream")]
    public Task SubscribeAuction(
        long auctionId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
