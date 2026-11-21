using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Services;

public interface IAuctionEventStream
{
    void Publish(string type, long auctionId);

    IAsyncEnumerable<AuctionNotification> SubscribeAsync(CancellationToken cancellationToken);
}
