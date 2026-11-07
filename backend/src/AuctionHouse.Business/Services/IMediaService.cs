namespace AuctionHouse.Business.Services;

public interface IMediaService
{
    Task<Stream?> OpenAsync(long mediaId, CancellationToken cancellationToken);
}
