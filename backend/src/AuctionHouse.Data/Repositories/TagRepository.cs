using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Rules;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data.Repositories;

public sealed class TagRepository : ITagRepository
{
    private readonly ApplicationDbContext _dbContext;

    public TagRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddMissingAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0)
            return;

        // Sorted so two transactions inserting the same new tags can't deadlock.
        var sortedNames = names.OrderBy(ListingRules.NormalizeTag, StringComparer.Ordinal).ToArray();
        var normalizedNames = sortedNames.Select(ListingRules.NormalizeTag).ToArray();

        await _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tags (name, normalized_name)
            SELECT * FROM unnest({sortedNames}, {normalizedNames})
            ON CONFLICT (normalized_name) DO NOTHING
            """,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Tag>> GetByNamesAsync(
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0)
            return [];

        var normalizedNames = names.Select(ListingRules.NormalizeTag).ToArray();

        return await _dbContext.Tags
            .Where(tag => normalizedNames.Contains(tag.NormalizedName))
            .ToListAsync(cancellationToken);
    }
}
