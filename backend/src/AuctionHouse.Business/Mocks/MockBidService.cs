using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Mapping;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Business.Mocks;

public sealed class MockBidService(MockState state, IAuctionEventStream events, TimeProvider timeProvider) : IBidService
{
    public Task<BidDto> PlaceAsync(long buyerUserId, long auctionId, PlaceBidDto request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        Bid bid;
        lock (state.Gate)
        {
            state.SettleEnded(now);
            var auction = state.Find(auctionId);
            if (auction.SellerUserId == buyerUserId)
                throw new UnauthorizedAccessException("You cannot bid on your own auction.");
            if (auction.GetStatus(now) != AuctionStatus.Active)
                throw new ConflictException("Bidding is only possible on active auctions.");

            var leader = auction.Bids.MaxBy(item => item.Amount);
            var minimum = (leader?.Amount ?? auction.StartingPrice) + auction.MinIncrement;
            if (request.Amount < minimum || request.Amount != decimal.Truncate(request.Amount))
                throw new ConflictException($"The minimum bid is {minimum:0} HUF.");

            var reserved = MockState.Reserved(request.Amount);
            var released = leader is null ? 0 : MockState.Reserved(leader.Amount);
            var available = state.Balances.GetValueOrDefault(buyerUserId, new BalanceDto(0, 0)).Available;
            if (reserved > available + (leader?.BuyerUserId == buyerUserId ? released : 0))
                throw new ConflictException($"Your available balance does not cover {reserved:0} HUF (bid and buyer fee).");

            if (leader is not null)
                state.Adjust(leader.BuyerUserId, released, -released);
            state.Adjust(buyerUserId, -reserved, reserved);
            bid = new Bid { BidId = state.NextId(), AuctionId = auctionId, BuyerUserId = buyerUserId, Amount = request.Amount, PlacedAt = now };
            auction.Bids.Add(bid);
        }
        events.Publish(AuctionEvents.BidPlaced, auctionId);
        return Task.FromResult(bid.ToDto(buyerUserId));
    }

    public Task<IReadOnlyList<BidDto>> GetAuctionHistoryAsync(long auctionId, long? viewerUserId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult<IReadOnlyList<BidDto>>(state.Find(auctionId).Bids
                .OrderByDescending(bid => bid.Amount)
                .Select(bid => bid.ToDto(viewerUserId))
                .ToList());
    }
}
