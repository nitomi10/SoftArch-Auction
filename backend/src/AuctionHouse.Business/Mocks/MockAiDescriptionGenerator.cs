using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Business.Mocks;

public sealed class MockAiDescriptionGenerator : IAiDescriptionGenerator
{
    public Task<ListingSuggestion> SuggestAsync(
        IReadOnlyList<Stream> images,
        IReadOnlyList<string> presetTags,
        CancellationToken cancellationToken) =>
        Task.FromResult(new ListingSuggestion(
            "Mock suggestion",
            "Written by the mock service, not by AI. Describe the item's condition, size and history.",
            presetTags.Take(2).ToList()));
}
