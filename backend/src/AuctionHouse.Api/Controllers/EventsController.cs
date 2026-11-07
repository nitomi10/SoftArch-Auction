using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/events")]
public sealed class EventsController : ControllerBase
{
    public EventsController(IAuctionEventStream eventStream)
    {
    }

    [HttpGet]
    [Produces("text/event-stream")]
    public Task Subscribe(CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
