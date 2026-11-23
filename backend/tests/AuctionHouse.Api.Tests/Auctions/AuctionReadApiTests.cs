using System.Net;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;

namespace AuctionHouse.Api.Tests.Auctions;

public sealed class AuctionReadApiTests : ApiTestBase
{
    [Fact]
    public async Task Search_ReturnsAuctionContractAsBareArray()
    {
        using var response = await Client.GetAsync("/api/auctions");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var auctions = document.RootElement;
        var firstAuction = auctions[0];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, auctions.ValueKind);
        Assert.Equal(3, auctions.GetArrayLength());
        Assert.Equal("Oak & linen armchair", firstAuction.GetProperty("title").GetString());
        Assert.Equal("active", firstAuction.GetProperty("status").GetString());
        Assert.True(firstAuction.TryGetProperty("startsAt", out _));
        Assert.True(firstAuction.TryGetProperty("bidIncrement", out _));
        Assert.True(firstAuction.TryGetProperty("images", out _));
    }

    [Fact]
    public async Task GetById_WhenAuctionExists_ReturnsAuction()
    {
        using var response = await Client.GetAsync("/api/auctions/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Oak & linen armchair", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetById_WhenAuctionDoesNotExist_ReturnsNotFound()
    {
        using var response = await Client.GetAsync("/api/auctions/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithTextAndStatusFilters_ReturnsMatchingAuction()
    {
        using var response = await Client.GetAsync("/api/auctions?q=chair&status=active");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(document.RootElement.EnumerateArray());
        Assert.Equal(1, document.RootElement[0].GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Search_WithTagMode_AllRequiresEveryTag()
    {
        using var anyResponse = await Client.GetAsync("/api/auctions?tags=Furniture&tags=Books&tagMode=any");
        using var allResponse = await Client.GetAsync("/api/auctions?tags=Furniture&tags=Books&tagMode=all");
        using var anyDocument = JsonDocument.Parse(await anyResponse.Content.ReadAsStringAsync());
        using var allDocument = JsonDocument.Parse(await allResponse.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, anyResponse.StatusCode);
        Assert.Equal(2, anyDocument.RootElement.GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, allResponse.StatusCode);
        Assert.Empty(allDocument.RootElement.EnumerateArray());
    }

    [Fact]
    public async Task Search_WithPriceAndDateRange_ReturnsOnlyAuctionsInRange()
    {
        var startsAfter = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));
        var endsBefore = Uri.EscapeDataString(DateTime.UtcNow.AddDays(2).ToString("O"));
        using var response = await Client.GetAsync(
            $"/api/auctions?minPrice=10000&maxPrice=10000&startsAfter={startsAfter}&endsBefore={endsBefore}");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(document.RootElement.EnumerateArray());
        Assert.Equal(1, document.RootElement[0].GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Search_SortNewestPlacesUpcomingAuctionFirst()
    {
        using var response = await Client.GetAsync("/api/auctions?sort=newest");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, document.RootElement[0].GetProperty("id").GetInt64());
    }

    [Theory]
    [InlineData("status=not-a-status")]
    [InlineData("sort=not-a-sort")]
    [InlineData("tagMode=not-a-mode")]
    public async Task Search_WithUnknownEnumFilter_ReturnsBadRequest(string query)
    {
        using var response = await Client.GetAsync($"/api/auctions?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetBidHistory_ForUnknownAuction_ReturnsNotFound()
    {
        using var response = await Client.GetAsync("/api/auctions/999999/bids");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
