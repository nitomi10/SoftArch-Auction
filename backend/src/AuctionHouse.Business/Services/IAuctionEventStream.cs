using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IAuctionEventStream
{
    void Publish(string type, long auctionId);

    IAsyncEnumerable<AuctionNotificationDto> SubscribeAsync(CancellationToken cancellationToken);
}
