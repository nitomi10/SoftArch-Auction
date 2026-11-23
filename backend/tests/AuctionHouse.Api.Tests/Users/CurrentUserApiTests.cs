using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;

namespace AuctionHouse.Api.Tests.Users;

public sealed class CurrentUserApiTests : ApiTestBase
{
    [Theory]
    [InlineData("GET", "/api/users/me")]
    [InlineData("PUT", "/api/users/me")]
    [InlineData("DELETE", "/api/users/me")]
    [InlineData("GET", "/api/users/me/balance")]
    [InlineData("POST", "/api/users/me/balance/deposits")]
    [InlineData("POST", "/api/users/me/balance/withdrawals")]
    [InlineData("GET", "/api/users/me/transactions")]
    [InlineData("GET", "/api/users/me/auctions")]
    [InlineData("GET", "/api/users/me/bids")]
    public async Task ProtectedEndpoint_WithoutAuthentication_ReturnsUnauthorized(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetBalance_ReturnsAvailableAndLockedAmounts()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.GetAsync("/api/users/me/balance");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var balance = document.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(200_000, balance.GetProperty("available").GetDecimal());
        Assert.Equal(0, balance.GetProperty("locked").GetDecimal());
    }

    [Fact]
    public async Task DepositsAndWithdrawals_UpdateBalanceAndRecordTransactions()
    {
        await LoginAsBuyerAsync();

        using var deposit = await Client.PostAsJsonAsync("/api/users/me/balance/deposits", new { amount = 2_500 });
        using var withdrawal = await Client.PostAsJsonAsync("/api/users/me/balance/withdrawals", new { amount = 500 });
        using var transactions = await Client.GetAsync("/api/users/me/transactions");
        using var document = JsonDocument.Parse(await transactions.Content.ReadAsStringAsync());
        var items = document.RootElement.EnumerateArray().ToArray();

        Assert.Equal(HttpStatusCode.OK, deposit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, withdrawal.StatusCode);
        Assert.Equal(HttpStatusCode.OK, transactions.StatusCode);
        Assert.Equal(202_000, (await withdrawal.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("available").GetDecimal());
        Assert.Equal(2, items.Length);
        Assert.Equal("Withdrawal", items[0].GetProperty("description").GetString());
        Assert.Equal(-500, items[0].GetProperty("amount").GetDecimal());
        Assert.Equal("Deposit", items[1].GetProperty("description").GetString());
        Assert.Equal(2_500, items[1].GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task Withdrawal_AboveAvailableBalance_ReturnsConflictProblem()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PostAsJsonAsync("/api/users/me/balance/withdrawals", new { amount = 300_000 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Deposit_WithNonPositiveAmount_ReturnsUnprocessableEntity()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PostAsJsonAsync("/api/users/me/balance/deposits", new { amount = 0 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProfile_ReturnsUpdatedProfile()
    {
        await LoginAsBuyerAsync();

        using var response = await Client.PutAsJsonAsync("/api/users/me", new
        {
            fullName = "Updated Buyer",
            email = "updated-buyer@example.com",
            password = (string?)null
        });
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Updated Buyer", document.RootElement.GetProperty("fullName").GetString());
        Assert.Equal("updated-buyer@example.com", document.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task GetAuctionsAndBids_ReturnOnlyTheSignedInUsersData()
    {
        await LoginAsSellerAsync();

        using var sellerAuctions = await Client.GetAsync("/api/users/me/auctions");
        using var sellerDocument = JsonDocument.Parse(await sellerAuctions.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, sellerAuctions.StatusCode);
        Assert.Equal(3, sellerDocument.RootElement.GetArrayLength());

        await Client.PostAsync("/api/auth/logout", content: null);
        await LoginAsBuyerAsync();
        using var bid = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });
        using var buyerBids = await Client.GetAsync("/api/users/me/bids");
        using var buyerDocument = JsonDocument.Parse(await buyerBids.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Created, bid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, buyerBids.StatusCode);
        Assert.Single(buyerDocument.RootElement.EnumerateArray());
        Assert.Equal(1, buyerDocument.RootElement[0].GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task DeleteAccount_WithoutActiveBids_DeletesAndSignsOut()
    {
        await LoginAsBuyerAsync();

        using var deletion = await Client.DeleteAsync("/api/users/me");
        using var profile = await Client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WithBidOnActiveAuction_ReturnsConflict()
    {
        await LoginAsBuyerAsync();
        using var bid = await Client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 11_000 });

        using var deletion = await Client.DeleteAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Created, bid.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deletion.StatusCode);
    }

    [Fact]
    public async Task DeleteSellerAccount_RemovesUpcomingAuctionAndCancelsActiveAuction()
    {
        await LoginAsSellerAsync();

        using var deletion = await Client.DeleteAsync("/api/users/me");
        using var activeAuction = await Client.GetAsync("/api/auctions/1");
        using var activeDocument = JsonDocument.Parse(await activeAuction.Content.ReadAsStringAsync());
        using var upcomingAuction = await Client.GetAsync("/api/auctions/2");

        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Equal(HttpStatusCode.OK, activeAuction.StatusCode);
        Assert.Equal("cancelled", activeDocument.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, activeDocument.RootElement.GetProperty("sellerId").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, upcomingAuction.StatusCode);
    }
}
