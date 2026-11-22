using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

public interface IAiDescriptionGenerator
{
    // The model should prefer presetTags, but may add a new tag when none fits.
    Task<ListingSuggestion> SuggestAsync(
        IReadOnlyList<Stream> images,
        IReadOnlyList<string> presetTags,
        CancellationToken cancellationToken);
}
