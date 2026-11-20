using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data.Repositories;

public sealed class TagRepository : ITagRepository
{
    private readonly ApplicationDbContext _dbContext;

    public TagRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Tag>> GetByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken)
    {
        var lowered = names.Select(name => name.ToLowerInvariant()).Distinct().ToList();
        return await _dbContext.Tags
            .Where(tag => lowered.Contains(tag.Name.ToLower()))
            .ToListAsync(cancellationToken);
    }

    public void Add(Tag tag) => _dbContext.Tags.Add(tag);
}
