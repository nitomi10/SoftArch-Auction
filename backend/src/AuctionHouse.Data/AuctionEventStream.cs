using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Data;

public sealed class AuctionEventStream : IAuctionEventStream
{
    public IAsyncEnumerable<AuctionNotificationDto> SubscribeAsync(
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
