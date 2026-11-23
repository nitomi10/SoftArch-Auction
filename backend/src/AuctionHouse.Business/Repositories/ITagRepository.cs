using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface ITagRepository
{
    Task AddMissingAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Tag>> GetByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken);
}
