using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> GetOrCreateAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken);
}
