using Microsoft.AspNetCore.Mvc;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/images")]
public sealed class ImagesController : ControllerBase
{
    public ImagesController(IMediaService mediaService)
    {
    }

    [HttpGet("{mediaId:long}")]
    public Task<IActionResult> GetImage(long mediaId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
