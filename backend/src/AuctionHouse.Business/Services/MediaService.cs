using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class MediaService : IMediaService
{
    public MediaService(IMediaRepository mediaRepository, IMediaStorage mediaStorage)
    {
    }

    public Task<Stream?> OpenAsync(long mediaId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
