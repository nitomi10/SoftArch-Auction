using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

public interface IAiDescriptionGenerator
{
    Task<ListingSuggestion> SuggestAsync(Stream image, CancellationToken cancellationToken);
}
