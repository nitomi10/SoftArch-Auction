using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Repositories;

public interface IMediaRepository
{
    Task<Media?> GetByIdAsync(long mediaId, CancellationToken cancellationToken);

    void Add(Media media);

    void Delete(Media media);
}
