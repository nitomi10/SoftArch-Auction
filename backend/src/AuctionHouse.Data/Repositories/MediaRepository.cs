using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Data.Repositories;

public sealed class MediaRepository : IMediaRepository
{
    public MediaRepository(ApplicationDbContext dbContext)
    {
    }

    public Task<Media?> GetByIdAsync(long mediaId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Add(Media media) =>
        throw new NotImplementedException();

    public void Delete(Media media) =>
        throw new NotImplementedException();
}
