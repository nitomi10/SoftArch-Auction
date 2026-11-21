namespace AuctionHouse.Business.Entities;

/// <summary>A listing title and description suggested by <see cref="Services.IAiDescriptionGenerator"/>.</summary>
public sealed record ListingSuggestion(string Title, string Description);
