using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Services;

namespace AuctionHouse.Business.Mocks;

public sealed class MockBidService(MockState state, IAuctionEventStream events, TimeProvider timeProvider) : IBidService
{
    public Task<Bid> PlaceAsync(long buyerUserId, long auctionId, decimal amount, CancellationToken cancellationToken)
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
            if (amount < minimum || amount != decimal.Truncate(amount))
                throw new ConflictException($"The minimum bid is {minimum:0} HUF.");

            var reserved = AuctionFinancialRules.ReservedAmount(amount);
            var released = leader?.BuyerUserId is null ? 0 : AuctionFinancialRules.ReservedAmount(leader.Amount);
            var available = state.Balances.GetValueOrDefault(buyerUserId, new Balance(0, 0)).Available;
            if (reserved > available + (leader?.BuyerUserId == buyerUserId ? released : 0))
                throw new ConflictException($"Your available balance does not cover {reserved:0} HUF (bid and buyer fee).");

            if (leader?.BuyerUserId is { } previousBuyerId)
                state.Adjust(previousBuyerId, released, -released);
            state.Adjust(buyerUserId, -reserved, reserved);
            bid = new Bid { BidId = state.NextId(), AuctionId = auctionId, BuyerUserId = buyerUserId, Amount = amount, PlacedAt = now };
            auction.Bids.Add(bid);
        }
        events.Publish(AuctionEvents.BidPlaced, auctionId);
        return Task.FromResult(bid);
    }

    public Task<IReadOnlyList<Bid>> GetAuctionHistoryAsync(long auctionId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            IReadOnlyList<Bid> bids = state.Find(auctionId).Bids.OrderByDescending(bid => bid.Amount).ToList();
            return Task.FromResult(bids);
        }
    }
}
