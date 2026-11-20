using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface ITagRepository
{
    /// <summary>Case-insensitive lookup of existing tags.</summary>
    Task<IReadOnlyList<Tag>> GetByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken);

    void Add(Tag tag);
}
