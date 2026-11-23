using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;

namespace AuctionHouse.Api.Tests.Auctions;

public sealed class AuctionManagementApiTests : ApiTestBase
{
    [Fact]
    public async Task CreateAuction_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var response = await Client.PostAsJsonAsync("/api/auctions", AuctionInput());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Seller_CanCreateUpdateAndDeleteUpcomingAuction()
    {
        await LoginAsSellerAsync();
        using var create = await Client.PostAsJsonAsync("/api/auctions", AuctionInput(tags: ["Vintage", "Furniture"]));
        using var createdDocument = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var auctionId = createdDocument.RootElement.GetProperty("id").GetInt64();

        using var update = await Client.PutAsJsonAsync(
            $"/api/auctions/{auctionId}",
            AuctionInput("Updated listing", ["Furniture"]));
        using var updatedDocument = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        using var delete = await Client.DeleteAsync($"/api/auctions/{auctionId}");
        using var getDeleted = await Client.GetAsync($"/api/auctions/{auctionId}");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("upcoming", createdDocument.RootElement.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Updated listing", updatedDocument.RootElement.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);
    }

    [Fact]
    public async Task AuctionUpdate_ByNonSeller_ReturnsForbidden()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PutAsJsonAsync("/api/auctions/2", AuctionInput("Not my auction"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ActiveAuction_CannotBeUpdated()
    {
        await LoginAsSellerAsync();

        using var response = await Client.PutAsJsonAsync("/api/auctions/1", AuctionInput("Too late"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateAuction_WithInvalidValues_ReturnsUnprocessableEntity()
    {
        await LoginAsSellerAsync();
        var invalidInput = new
        {
            title = "",
            description = "",
            startingPrice = -1,
            bidIncrement = 0,
            startsAt = DateTime.UtcNow.AddDays(1),
            endsAt = DateTime.UtcNow.AddDays(2),
            tags = Array.Empty<string>()
        };

        using var response = await Client.PostAsJsonAsync("/api/auctions", invalidInput);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Seller_CanCancelActiveAuction()
    {
        await LoginAsSellerAsync();

        using var cancel = await Client.PostAsync("/api/auctions/1/cancel", content: null);
        using var auction = await Client.GetAsync("/api/auctions/1");
        using var document = JsonDocument.Parse(await auction.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Equal("cancelled", document.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Seller_CanCloseActiveAuctionEarly()
    {
        await LoginAsSellerAsync();

        using var close = await Client.PostAsync("/api/auctions/1/close", content: null);
        using var auction = await Client.GetAsync("/api/auctions/1");
        using var document = JsonDocument.Parse(await auction.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NoContent, close.StatusCode);
        Assert.Equal("closed", document.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task ClosingWithLeadingBid_SettlesSellerAndReleasesBuyerHold()
    {
        await LoginAsBuyerAsync();
        using var bid = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });
        using var buyerLogout = await Client.PostAsync("/api/auth/logout", content: null);
        await LoginAsSellerAsync();
        using var close = await Client.PostAsync("/api/auctions/1/close", content: null);
        using var sellerBalance = await Client.GetAsync("/api/users/me/balance");
        using var sellerDocument = JsonDocument.Parse(await sellerBalance.Content.ReadAsStringAsync());

        using var sellerLogout = await Client.PostAsync("/api/auth/logout", content: null);
        await LoginAsBuyerAsync();
        using var buyerBalance = await Client.GetAsync("/api/users/me/balance");
        using var buyerDocument = JsonDocument.Parse(await buyerBalance.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Created, bid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, buyerLogout.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, close.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, sellerLogout.StatusCode);
        Assert.Equal(11_000, sellerDocument.RootElement.GetProperty("available").GetDecimal());
        Assert.Equal(0, buyerDocument.RootElement.GetProperty("locked").GetDecimal());
        Assert.True(buyerDocument.RootElement.GetProperty("available").GetDecimal() < 200_000);
    }

    [Fact]
    public async Task CancellingWithLeadingBid_RefundsBuyerHold()
    {
        await LoginAsBuyerAsync();
        using var bid = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });
        using var buyerLogout = await Client.PostAsync("/api/auth/logout", content: null);
        await LoginAsSellerAsync();
        using var cancel = await Client.PostAsync("/api/auctions/1/cancel", content: null);

        using var sellerLogout = await Client.PostAsync("/api/auth/logout", content: null);
        await LoginAsBuyerAsync();
        using var buyerBalance = await Client.GetAsync("/api/users/me/balance");
        using var buyerDocument = JsonDocument.Parse(await buyerBalance.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Created, bid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, buyerLogout.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, sellerLogout.StatusCode);
        Assert.Equal(200_000, buyerDocument.RootElement.GetProperty("available").GetDecimal());
        Assert.Equal(0, buyerDocument.RootElement.GetProperty("locked").GetDecimal());
    }
}
