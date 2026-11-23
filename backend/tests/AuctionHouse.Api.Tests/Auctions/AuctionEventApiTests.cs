using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuctionHouse.Api.Tests.Infrastructure;

namespace AuctionHouse.Api.Tests.Auctions;

public sealed class AuctionEventApiTests : ApiTestBase
{
    [Fact]
    public async Task AllEvents_StreamsCreatedAuctionNotification()
    {
        await LoginAsSellerAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auctions/events");
        using var response = await Client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            timeout.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        using var create = await Client.PostAsJsonAsync("/api/auctions", AuctionInput("SSE listing"));
        using var createdDocument = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var auctionId = createdDocument.RootElement.GetProperty("id").GetInt64();
        using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var reader = new StreamReader(stream);
        var eventLines = await ReadEventBlockAsync(reader, timeout.Token);
        var data = ReadEventData(eventLines);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Contains("event: auction.created", eventLines);
        Assert.Equal(auctionId, data.GetProperty("auctionId").GetInt64());
        Assert.Equal("auction.created", data.GetProperty("type").GetString());
    }

    [Fact]
    public async Task AuctionEvents_OnlyStreamsNotificationsForThatAuction()
    {
        await LoginAsSellerAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auctions/1/events");
        using var response = await Client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            timeout.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        using var unrelatedUpdate = await Client.PutAsJsonAsync("/api/auctions/2", AuctionInput("Unrelated update"));
        using var close = await Client.PostAsync("/api/auctions/1/close", content: null);
        using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var reader = new StreamReader(stream);
        var eventLines = await ReadEventBlockAsync(reader, timeout.Token);
        var data = ReadEventData(eventLines);

        Assert.Equal(HttpStatusCode.OK, unrelatedUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, close.StatusCode);
        Assert.Contains("event: auction.closed", eventLines);
        Assert.Equal(1, data.GetProperty("auctionId").GetInt64());
    }

    private static async Task<List<string>> ReadEventBlockAsync(
        StreamReader reader,
        CancellationToken cancellationToken)
    {
        var lines = new List<string>();
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (lines.Count > 0)
                    return lines;
                continue;
            }

            lines.Add(line);
        }

        return lines;
    }

    private static JsonElement ReadEventData(IEnumerable<string> lines)
    {
        var dataLine = Assert.Single(lines, line => line.StartsWith("data: ", StringComparison.Ordinal));
        using var document = JsonDocument.Parse(dataLine[6..]);
        return document.RootElement.Clone();
    }
}
