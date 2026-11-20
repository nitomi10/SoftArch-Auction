using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Data.Repositories;

public sealed class MediaRepository : IMediaRepository
{
    private readonly ApplicationDbContext _dbContext;

    public MediaRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Media?> GetByIdAsync(long mediaId, CancellationToken cancellationToken) =>
        await _dbContext.Media.FindAsync([mediaId], cancellationToken);

    public void Add(Media media) => _dbContext.Media.Add(media);

    public void Delete(Media media) => _dbContext.Media.Remove(media);
}
