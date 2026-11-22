using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

public interface IAiDescriptionGenerator
{
    Task<ListingSuggestion> SuggestAsync(
        IReadOnlyList<Stream> images,
        IReadOnlyList<string> presetTags,
        CancellationToken cancellationToken);
}
