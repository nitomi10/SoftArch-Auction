using AuctionHouse.Api.Dtos;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuctionHouse.Api.Controllers;

[ApiController]
[Route("api/ai")]
public sealed class AiController(ListingSuggestionService suggestions) : ControllerBase
{
    [HttpGet("status")]
    [Authorize]
    public ActionResult<AiStatusDto> Status() => Ok(new AiStatusDto(suggestions.IsAvailable));
}
