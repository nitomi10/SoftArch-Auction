using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;

namespace AuctionHouse.Api.Tests.Auctions;

public sealed class AuctionMediaApiTests : ApiTestBase
{
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/r2kAAAAASUVORK5CYII=");

    [Fact]
    public async Task UploadAndRemoveImage_AsSeller_UpdatesAuctionImages()
    {
        await LoginAsSellerAsync();
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(OnePixelPng);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "item.png");

        using var upload = await Client.PostAsync("/api/auctions/2/images", form);
        using var uploadedDocument = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var imageId = uploadedDocument.RootElement.GetProperty("id").GetInt64();
        using var remove = await Client.DeleteAsync($"/api/auctions/2/images/{imageId}");
        using var auction = await Client.GetAsync("/api/auctions/2");
        using var auctionDocument = JsonDocument.Parse(await auction.Content.ReadAsStringAsync());
        var images = auctionDocument.RootElement.GetProperty("images");

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        Assert.StartsWith("data:image/png;base64,", uploadedDocument.RootElement.GetProperty("url").GetString());
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Single(images.EnumerateArray());
        Assert.Equal(2, images[0].GetProperty("id").GetInt64());
        Assert.NotEqual(imageId, images[0].GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task UploadEmptyImage_ReturnsUnprocessableEntity()
    {
        await LoginAsSellerAsync();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent([]), "file", "empty.png");

        using var response = await Client.PostAsync("/api/auctions/2/images", form);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task UploadImage_LargerThanFiveMegabytes_ReturnsUnprocessableEntity()
    {
        await LoginAsSellerAsync();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(new byte[5 * 1024 * 1024 + 1]), "file", "large.png");

        using var response = await Client.PostAsync("/api/auctions/2/images", form);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task UploadImage_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(OnePixelPng), "file", "item.png");

        using var response = await Client.PostAsync("/api/auctions/2/images", form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AiSuggestions_WithImage_ReturnsListingSuggestion()
    {
        await LoginAsBuyerAsync();
        using var form = new MultipartFormDataContent();
        var image = new ByteArrayContent(OnePixelPng);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(image, "files", "item.png");

        using var response = await Client.PostAsync("/api/auctions/ai-suggestions", form);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Mock suggestion", document.RootElement.GetProperty("title").GetString());
        Assert.True(document.RootElement.GetProperty("description").GetString()?.Length > 0);
    }

    [Fact]
    public async Task AiSuggestions_WithoutFiles_ReturnsUnprocessableEntity()
    {
        await LoginAsBuyerAsync();
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("no image attached"), "note");

        using var response = await Client.PostAsync("/api/auctions/ai-suggestions", form);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
