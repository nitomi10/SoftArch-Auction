namespace AuctionHouse.Data.Ai;

// ApiKey is a secret: set it only through the environment (Ai__ApiKey).
public sealed class AiOptions
{
    public string BaseUrl { get; set; } = "";

    public string Model { get; set; } = "";

    public int TimeoutSeconds { get; set; }

    public string? ApiKey { get; set; }
}
