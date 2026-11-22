namespace AuctionHouse.Business.Entities;

public sealed record ListingSuggestion(string Title, string Description, IReadOnlyList<string> Tags);
