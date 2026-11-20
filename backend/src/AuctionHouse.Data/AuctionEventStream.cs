using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Data;

/// <summary>In-process broadcaster (singleton). Slow subscribers drop their oldest events.</summary>
public sealed class AuctionEventStream : IAuctionEventStream
{
    private readonly ConcurrentDictionary<Channel<AuctionNotificationDto>, byte> _subscribers = new();
    private long _lastId;

    public void Publish(string type, long auctionId)
    {
        var notification = new AuctionNotificationDto(Interlocked.Increment(ref _lastId), type, auctionId);
        foreach (var subscriber in _subscribers.Keys)
            subscriber.Writer.TryWrite(notification);
    }

    public async IAsyncEnumerable<AuctionNotificationDto> SubscribeAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var channel = Channel.CreateBounded<AuctionNotificationDto>(
            new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.DropOldest });
        _subscribers.TryAdd(channel, 0);
        // A client disconnecting is the normal end of a stream: completing the channel ends the loop
        // instead of throwing OperationCanceledException through the response pipeline.
        using var registration = cancellationToken.Register(() => channel.Writer.TryComplete());
        try
        {
            await foreach (var notification     in channel.Reader.ReadAllAsync())
            {
                if (cancellationToken.IsCancellationRequested)
                    yield break;
                yield return notification;
            }
        }
        finally
        {
            _subscribers.TryRemove(channel, out _);
        }
    }
}
