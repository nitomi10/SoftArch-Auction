using AuctionHouse.Business.Dtos;

namespace AuctionHouse.Business.Services;

public interface IAuctionEventStream
{
    IAsyncEnumerable<AuctionNotificationDto> SubscribeAsync(CancellationToken cancellationToken);
}
