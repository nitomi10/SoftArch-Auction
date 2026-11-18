using Microsoft.AspNetCore.Http;

namespace AuctionHouse.Api.Requests;

public sealed class CreateAuctionRequest
{
    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public DateTime StartDate { get; init; }

    public DateTime EndDate { get; init; }

    public decimal StartingPrice { get; init; }

    public decimal MinIncrement { get; init; }

    public List<IFormFile> Images { get; init; } = [];

    public bool UseAi { get; init; }
}
