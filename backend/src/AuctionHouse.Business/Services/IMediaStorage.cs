namespace AuctionHouse.Business.Services;

public interface IMediaStorage
{
    Task<string> SaveAsync(Stream image, CancellationToken cancellationToken);

    Task<Stream?> OpenAsync(string blobId, CancellationToken cancellationToken);

    Task DeleteAsync(string blobId, CancellationToken cancellationToken);
}
