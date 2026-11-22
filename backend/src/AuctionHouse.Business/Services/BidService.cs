using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;

namespace AuctionHouse.Business.Services;

public sealed class BidService : IBidService
{
    private readonly TimeProvider _timeProvider;
    private readonly IAuctionRepository _auctionRepository;
    private readonly IBidRepository _bidRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuctionEventStream _eventStream;
    private readonly IUnitOfWork _unitOfWork;

    public BidService(
        TimeProvider timeProvider,
        IAuctionRepository auctionRepository,
        IBidRepository bidRepository,
        IUserRepository userRepository,
        IAuctionEventStream eventStream,
        IUnitOfWork unitOfWork)
    {
        _timeProvider = timeProvider;
        _auctionRepository = auctionRepository;
        _bidRepository = bidRepository;
        _userRepository = userRepository;
        _eventStream = eventStream;
        _unitOfWork = unitOfWork;
    }

    public async Task<Bid> PlaceAsync(
        long buyerUserId,
        long auctionId,
        decimal amount,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var buyer = await _userRepository.GetByIdAsync(buyerUserId, cancellationToken) ?? throw new NotFoundException("Buyer not found.");

        var totalCost = AuctionFinancialRules.ReservedAmount(amount);
        if (buyer.Balance < totalCost)
            throw new ConflictException($"Your available balance does not cover {totalCost:0} HUF (bid and buyer fee).");
        
        var auction = await _auctionRepository.GetByIdAsync(auctionId, cancellationToken);
        if (auction == null)
            throw new NotFoundException("Auction not found.");

        if (auction.SellerUserId == buyerUserId)
            throw new UnauthorizedAccessException("You cannot bid on your own auction.");

        if (auction.GetStatus(now) != AuctionStatus.Active)
            throw new ConflictException("Bidding is only possible on active auctions.");

        var leading = auction.Leader;
        var minimum = (leading?.Amount ?? auction.StartingPrice) + auction.MinIncrement;
        if (amount < minimum || amount != decimal.Truncate(amount))
            throw new ConflictException($"The minimum bid is {minimum:0} HUF.");

        // Put the total cost to be deduced from the buyer on hold
        buyer.Balance -= totalCost;
        buyer.Hold += totalCost;
        _userRepository.Update(buyer);

        // Restore the amount put on hold for the previous bidder, if any
        if (leading != null)
        {
            var previousBuyer = leading.Buyer;
            var previousTotalCost = AuctionFinancialRules.ReservedAmount(leading.Amount);
            buyer.Hold -= previousTotalCost;
            buyer.Balance += previousTotalCost;
            _userRepository.Update(previousBuyer);
        }

        // Place the bid
        var bid = new Bid { Buyer = buyer, Auction = auction, Amount = amount, PlacedAt = now };
        _bidRepository.Add(bid);

        _eventStream.Publish(AuctionEvents.BidPlaced, buyerUserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return bid;
    }

    public async Task<IReadOnlyList<Bid>> GetAuctionHistoryAsync(long auctionId, CancellationToken cancellationToken)
    {
        var bids = await _bidRepository.GetByAuctionAsync(auctionId, cancellationToken);
        return bids;
    }
}
