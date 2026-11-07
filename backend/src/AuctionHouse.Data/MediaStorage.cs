using AuctionHouse.Business.Services;

namespace AuctionHouse.Data;

public sealed class MediaStorage : IMediaStorage
{
    public Task<string> SaveAsync(Stream image, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Stream?> OpenAsync(string blobId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DeleteAsync(string blobId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
