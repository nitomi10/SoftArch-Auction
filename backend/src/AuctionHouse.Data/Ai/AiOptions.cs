namespace AuctionHouse.Data.Ai;

// ApiKey is a secret, so it comes only from the environment (Ai__ApiKey), never from appsettings.json.
public sealed class AiOptions
{
    public string BaseUrl { get; set; } = "";

    public string Model { get; set; } = "";

    public int TimeoutSeconds { get; set; }

    public string? ApiKey { get; set; }
}
