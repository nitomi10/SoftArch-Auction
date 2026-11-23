using System.Globalization;
using System.Net.ServerSentEvents;
using System.Security.Claims;
using System.Text.Json;
using AuctionHouse.Api.Dtos;
using AuctionHouse.Api.Mapping;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/auctions")]
public sealed class AuctionsController(
    IAuctionService auctionService,
    IBidService bidService,
    IAuctionEventStream eventStream,
    TimeProvider timeProvider) : ControllerBase
{
    /// <summary>The signed-in user, or <c>null</c> on anonymous requests.</summary>
    private long? ViewerId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>The signed-in user on <c>[Authorize]</c> endpoints.</summary>
    private long UserId => ViewerId!.Value;

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Resolves a stored blob id to a URL the browser can request. Images are stored inline
    /// (data URIs), so the blob id already is the URL.</summary>
    private static string ImageUrl(string blobId) => $"/uploads/{blobId}";

    private AuctionDto ToDto(Business.Entities.Auction auction) => auction.ToDto(ViewerId, Now, ImageUrl);

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<AuctionDto>>> Search(
        [FromQuery] AuctionFilterDto filter,
        CancellationToken cancellationToken)
    {
        var auctions = await auctionService.SearchAsync(filter.ToQuery(), cancellationToken);
        return Ok(auctions.Select(ToDto).ToList());
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<AuctionDto>> Create(
        AuctionInputDto request,
        CancellationToken cancellationToken)
    {
        var auction = await auctionService.CreateAsync(UserId, request.ToEntity(), request.Tags, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { auctionId = auction.AuctionId }, ToDto(auction));
    }

    [HttpGet("{auctionId:long}")]
    [AllowAnonymous]
    public async Task<ActionResult<AuctionDto>> GetById(
        long auctionId,
        CancellationToken cancellationToken) =>
        await auctionService.GetByIdAsync(auctionId, cancellationToken) is { } auction
            ? Ok(ToDto(auction))
            : NotFound();

    [HttpPut("{auctionId:long}")]
    [Authorize]
    public async Task<ActionResult<AuctionDto>> Update(
        long auctionId,
        AuctionInputDto request,
        CancellationToken cancellationToken)
    {
        var auction = await auctionService.UpdateAsync(UserId, auctionId, request.ToEntity(), request.Tags, cancellationToken);
        return Ok(ToDto(auction));
    }

    [HttpDelete("{auctionId:long}")]
    [Authorize]
    public async Task<IActionResult> Delete(long auctionId, CancellationToken cancellationToken)
    {
        await auctionService.DeleteAsync(UserId, auctionId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{auctionId:long}/cancel")]
    [Authorize]
    public async Task<IActionResult> Cancel(long auctionId, CancellationToken cancellationToken)
    {
        await auctionService.TerminateAsync(UserId, auctionId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{auctionId:long}/close")]
    [Authorize]
    public async Task<IActionResult> Close(long auctionId, CancellationToken cancellationToken)
    {
        await auctionService.CloseEarlyAsync(UserId, auctionId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{auctionId:long}/bids")]
    [Authorize]
    public async Task<ActionResult<BidDto>> PlaceBid(
        long auctionId,
        PlaceBidDto request,
        CancellationToken cancellationToken)
    {
        var bid = await bidService.PlaceAsync(UserId, auctionId, request.Amount, cancellationToken);
        return CreatedAtAction(nameof(GetBidHistory), new { auctionId }, bid.ToDto(ViewerId));
    }

    [HttpGet("{auctionId:long}/bids")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<BidDto>>> GetBidHistory(
        long auctionId,
        CancellationToken cancellationToken)
    {
        var bids = await bidService.GetAuctionHistoryAsync(auctionId, cancellationToken);
        return Ok(bids.Select(bid => bid.ToDto(ViewerId)).ToList());
    }

    [HttpPost("{auctionId:long}/images")]
    [Authorize]
    public async Task<ActionResult<AuctionImageDto>> UploadImage(
        long auctionId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var image = file.OpenReadStream();
        var media = await auctionService.AddImageAsync(UserId, auctionId, image, cancellationToken);
        var result = media.ToDto(ImageUrl);
        return Created(result.Url, result);
    }

    [HttpDelete("{auctionId:long}/images/{imageId:long}")]
    [Authorize]
    public async Task<IActionResult> RemoveImage(
        long auctionId,
        long imageId,
        CancellationToken cancellationToken)
    {
        await auctionService.RemoveImageAsync(UserId, auctionId, imageId, cancellationToken);
        return NoContent();
    }

    [HttpPost("ai-suggestions")]
    [Authorize]
    [RequestSizeLimit(55 * 1024 * 1024)] // 10 photos x 5 MB plus multipart overhead
    public async Task<ActionResult<ListingSuggestionDto>> Suggest(
        [FromForm] List<IFormFile>? files,
        [FromServices] ListingSuggestionService suggestions,
        CancellationToken cancellationToken)
    {
        if (!suggestions.IsAvailable)
            return Problem("AI suggestions are not configured.", statusCode: StatusCodes.Status501NotImplemented);
        if (files is null || files.Count == 0)
            return Problem("Add at least one photo.", statusCode: StatusCodes.Status422UnprocessableEntity);

        var images = files.Select(file => file.OpenReadStream()).ToList();
        try
        {
            var suggestion = await suggestions.SuggestAsync(images, cancellationToken);
            return Ok(suggestion.ToDto());
        }
        finally
        {
            foreach (var image in images)
                await image.DisposeAsync();
        }
    }

    /// <summary>Every auction event; clients refetch their filtered list when one arrives.</summary>
    [HttpGet("events")]
    [AllowAnonymous]
    [Produces("text/event-stream")]
    public Task SubscribeAll(CancellationToken cancellationToken) =>
        WriteEventsAsync(eventStream.SubscribeAsync(cancellationToken), cancellationToken);

    [HttpGet("{auctionId:long}/events")]
    [AllowAnonymous]
    [Produces("text/event-stream")]
    public Task SubscribeAuction(long auctionId, CancellationToken cancellationToken) =>
        WriteEventsAsync(
            eventStream.SubscribeAsync(cancellationToken).Where(notification => notification.AuctionId == auctionId),
            cancellationToken);

    /// <summary>Flushes the headers first, so clients see the open stream before the first event.</summary>
    private async Task WriteEventsAsync(
        IAsyncEnumerable<AuctionNotification> notifications,
        CancellationToken cancellationToken)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        await Response.Body.FlushAsync(cancellationToken);

        var items = notifications.Select(notification =>
            new SseItem<AuctionNotificationDto>(notification.ToDto(), notification.Type)
            {
                EventId = notification.Id.ToString(CultureInfo.InvariantCulture),
            });
        await SseFormatter.WriteAsync(
            items,
            Response.Body,
            (item, writer) =>
            {
                using var json = new Utf8JsonWriter(writer);
                JsonSerializer.Serialize(json, item.Data, JsonSerializerOptions.Web);
            },
            cancellationToken);
    }
}
