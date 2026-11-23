using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;
using AuctionHouse.Business.Mocks;

namespace AuctionHouse.Api.Tests.Auth;

public sealed class AuthenticationApiTests : ApiTestBase
{
    [Fact]
    public async Task GetProfile_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var response = await Client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithSeededBuyer_AllowsReadingProfile()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            email = MockState.BuyerEmail,
            password = MockState.SeedPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith("auctionhouse.auth=", StringComparison.Ordinal));

        using var profile = await Client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);

        using var document = JsonDocument.Parse(await profile.Content.ReadAsStringAsync());
        Assert.Equal(MockState.BuyerEmail, document.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            email = MockState.BuyerEmail,
            password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_WithValidDetails_CreatesAndSignsInUser()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "New API User",
            email = "new-user@example.com",
            password = "Strong-Password-123!"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/users/me", response.Headers.Location?.OriginalString);

        using var profile = await Client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);

        using var document = JsonDocument.Parse(await profile.Content.ReadAsStringAsync());
        Assert.Equal("New API User", document.RootElement.GetProperty("fullName").GetString());
        Assert.Equal("new-user@example.com", document.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Register_WithWeakPassword_ReturnsIdentityValidationErrors()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "New API User",
            email = "weak-password@example.com",
            password = "weak"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Logout_ClearsTheAuthenticatedSession()
    {
        await LoginAsBuyerAsync();

        using var logout = await Client.PostAsync("/api/auth/logout", content: null);
        using var profile = await Client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ChangesCredentialsAndKeepsSession()
    {
        await LoginAsBuyerAsync();

        using var change = await Client.PostAsJsonAsync("/api/auth/password", new
        {
            oldPassword = MockState.SeedPassword,
            newPassword = "Changed-Password-123!"
        });
        using var profile = await Client.GetAsync("/api/users/me");
        using var logout = await Client.PostAsync("/api/auth/logout", content: null);
        using var oldLogin = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            email = MockState.BuyerEmail,
            password = MockState.SeedPassword
        });
        using var newLogin = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            email = MockState.BuyerEmail,
            password = "Changed-Password-123!"
        });

        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/password", new
        {
            oldPassword = MockState.SeedPassword,
            newPassword = "Changed-Password-123!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
