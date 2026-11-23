using System.Net.Http.Json;
using AuctionHouse.Business.Mocks;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AuctionHouse.Api.Tests.Infrastructure;

public abstract class ApiTestBase : IDisposable
{
    private readonly AuctionHouseApiFactory _factory;

    protected HttpClient Client { get; }

    protected ApiTestBase()
    {
        _factory = new AuctionHouseApiFactory();
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
    }

    protected async Task LoginAsBuyerAsync()
    {
        await LoginAsync(MockState.BuyerEmail, MockState.SeedPassword);
    }

    protected async Task LoginAsSellerAsync()
    {
        await LoginAsync(MockState.SellerEmail, MockState.SeedPassword);
    }

    protected async Task LoginAsync(string email, string password)
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password
        });

        response.EnsureSuccessStatusCode();
    }

    protected HttpClient CreateAnonymousClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

    protected static object AuctionInput(
        string title = "Test listing",
        string[]? tags = null,
        decimal startingPrice = 10_000,
        decimal bidIncrement = 1_000)
    {
        var startsAt = DateTime.UtcNow.AddDays(1);
        return new
        {
            title,
            description = "A listing created by an API test.",
            startingPrice,
            bidIncrement,
            startsAt,
            endsAt = startsAt.AddDays(2),
            tags = tags ?? []
        };
    }

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
    }
}
