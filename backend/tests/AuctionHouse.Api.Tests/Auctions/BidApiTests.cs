using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;

namespace AuctionHouse.Api.Tests.Auctions;

public sealed class BidApiTests : ApiTestBase
{
    [Fact]
    public async Task PlaceBid_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var response = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PlaceBid_OnActiveAuction_UpdatesHistoryAndBalance()
    {
        await LoginAsBuyerAsync();

        using var place = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });
        using var bidDocument = JsonDocument.Parse(await place.Content.ReadAsStringAsync());
        using var history = await Client.GetAsync("/api/auctions/1/bids");
        using var historyDocument = JsonDocument.Parse(await history.Content.ReadAsStringAsync());
        using var balanceResponse = await Client.GetAsync("/api/users/me/balance");
        using var balanceDocument = JsonDocument.Parse(await balanceResponse.Content.ReadAsStringAsync());
        using var anonymousClient = CreateAnonymousClient();
        using var anonymousHistory = await anonymousClient.GetAsync("/api/auctions/1/bids");
        using var anonymousDocument = JsonDocument.Parse(await anonymousHistory.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Created, place.StatusCode);
        Assert.Equal(11_000, bidDocument.RootElement.GetProperty("amount").GetDecimal());
        Assert.True(bidDocument.RootElement.GetProperty("isMine").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        Assert.True(historyDocument.RootElement[0].GetProperty("isMine").GetBoolean());
        Assert.False(anonymousDocument.RootElement[0].GetProperty("isMine").GetBoolean());
        Assert.True(balanceDocument.RootElement.GetProperty("locked").GetDecimal() > 11_000);
        Assert.True(balanceDocument.RootElement.GetProperty("available").GetDecimal() < 200_000);
    }

    [Fact]
    public async Task PlaceBid_OnInactiveAuction_ReturnsConflict()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PostAsJsonAsync("/api/auctions/2/bids", new { amount = 11_000 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PlaceBid_BelowRequiredIncrement_ReturnsConflict()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 10_999 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PlaceBid_WhenBalanceDoesNotCoverBidAndFee_ReturnsConflict()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 300_000 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PlaceBid_OnOwnAuction_ReturnsForbidden()
    {
        await LoginAsSellerAsync();

        using var response = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetBidHistory_IsAvailableToAnonymousUsers()
    {
        using var response = await Client.GetAsync("/api/auctions/1/bids");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(document.RootElement.EnumerateArray());
    }
}
