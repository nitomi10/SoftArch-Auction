using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Services;
using NSubstitute;

namespace AuctionHouse.Unit.Tests.Services;

public sealed class BidServiceTests
{
    private const long BuyerId = 42;
    private const long AuctionId = 100;
    private const long SellerId = 7;
    private static readonly DateTimeOffset FixedTime = new(2025, 2, 3, 4, 5, 6, TimeSpan.Zero);

    [Fact]
    public async Task PlaceAsync_WhenBuyerDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.PlaceAsync(BuyerId, AuctionId, 110, CancellationToken.None));

        await fixture.AuctionRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<long>(), Arg.Any<CancellationToken>());
        fixture.BidRepository.DidNotReceive().Add(Arg.Any<Bid>());
        await fixture.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlaceAsync_WhenBuyerCannotCoverBidAndFee_ThrowsConflict()
    {
        var fixture = new Fixture();
        fixture.UserRepository.GetByIdAsync(BuyerId, CancellationToken.None)
            .Returns(new ApplicationUser { Id = BuyerId, Balance = 115 });

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.PlaceAsync(BuyerId, AuctionId, 110, CancellationToken.None));

        await fixture.AuctionRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<long>(), Arg.Any<CancellationToken>());
        fixture.BidRepository.DidNotReceive().Add(Arg.Any<Bid>());
    }

    [Fact]
    public async Task PlaceAsync_WhenAuctionDoesNotExist_ThrowsNotFound()
    {
        var fixture = new Fixture();
        fixture.UserRepository.GetByIdAsync(BuyerId, CancellationToken.None)
            .Returns(new ApplicationUser { Id = BuyerId, Balance = 500 });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Service.PlaceAsync(BuyerId, AuctionId, 110, CancellationToken.None));

        fixture.BidRepository.DidNotReceive().Add(Arg.Any<Bid>());
    }

    [Fact]
    public async Task PlaceAsync_WhenBuyerIsSeller_ThrowsUnauthorized()
    {
        var fixture = new Fixture();
        fixture.UserRepository.GetByIdAsync(SellerId, CancellationToken.None)
            .Returns(new ApplicationUser { Id = SellerId, Balance = 500 });
        fixture.AuctionRepository.GetByIdAsync(AuctionId, CancellationToken.None)
            .Returns(CreateActiveAuction());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.Service.PlaceAsync(SellerId, AuctionId, 110, CancellationToken.None));

        fixture.BidRepository.DidNotReceive().Add(Arg.Any<Bid>());
        await fixture.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task PlaceAsync_WhenAuctionIsNotActive_ThrowsConflict(bool cancelled, bool completedEarly)
    {
        var fixture = new Fixture();
        fixture.UserRepository.GetByIdAsync(BuyerId, CancellationToken.None)
            .Returns(new ApplicationUser { Id = BuyerId, Balance = 500 });
        var auction = CreateActiveAuction();
        auction.Cancellation = cancelled;
        auction.EarlyCompletion = completedEarly;
        fixture.AuctionRepository.GetByIdAsync(AuctionId, CancellationToken.None).Returns(auction);

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.PlaceAsync(BuyerId, AuctionId, 110, CancellationToken.None));

        fixture.BidRepository.DidNotReceive().Add(Arg.Any<Bid>());
        fixture.UserRepository.DidNotReceive().Update(Arg.Any<ApplicationUser>());
    }

    [Theory]
    [InlineData(109)]
    [InlineData(110.5)]
    public async Task PlaceAsync_WhenBidIsBelowMinimumOrFractional_ThrowsConflict(decimal amount)
    {
        var fixture = new Fixture();
        fixture.UserRepository.GetByIdAsync(BuyerId, CancellationToken.None)
            .Returns(new ApplicationUser { Id = BuyerId, Balance = 500 });
        fixture.AuctionRepository.GetByIdAsync(AuctionId, CancellationToken.None)
            .Returns(CreateActiveAuction());

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Service.PlaceAsync(BuyerId, AuctionId, amount, CancellationToken.None));

        fixture.BidRepository.DidNotReceive().Add(Arg.Any<Bid>());
        fixture.UserRepository.DidNotReceive().Update(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task PlaceAsync_WhenBidIsValid_ReservesFundsAddsBidAndPublishesEvent()
    {
        var fixture = new Fixture();
        var buyer = new ApplicationUser { Id = BuyerId, Balance = 500, Hold = 20 };
        var auction = CreateActiveAuction();
        fixture.UserRepository.GetByIdAsync(BuyerId, CancellationToken.None).Returns(buyer);
        fixture.AuctionRepository.GetByIdAsync(AuctionId, CancellationToken.None).Returns(auction);

        var result = await fixture.Service.PlaceAsync(BuyerId, AuctionId, 110, CancellationToken.None);

        Assert.Same(buyer, result.Buyer);
        Assert.Same(auction, result.Auction);
        Assert.Equal(110, result.Amount);
        Assert.Equal(FixedTime.UtcDateTime, result.PlacedAt);
        Assert.Equal(384, buyer.Balance);
        Assert.Equal(136, buyer.Hold);
        fixture.UserRepository.Received(1).Update(buyer);
        fixture.BidRepository.Received(1).Add(result);
        fixture.EventStream.Received(1).Publish(AuctionEvents.BidPlaced, AuctionId);
        await fixture.UnitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task PlaceAsync_WhenReplacingLeader_ReleasesFundsToPreviousBidder()
    {
        var fixture = new Fixture();
        var buyer = new ApplicationUser { Id = BuyerId, Balance = 500 };
        var previousBuyer = new ApplicationUser { Id = 13, Balance = 50, Hold = 105 };
        var auction = CreateActiveAuction();
        auction.Bids.Add(new Bid
        {
            Buyer = previousBuyer,
            Amount = 100,
            Auction = auction,
        });
        fixture.UserRepository.GetByIdAsync(BuyerId, CancellationToken.None).Returns(buyer);
        fixture.AuctionRepository.GetByIdAsync(AuctionId, CancellationToken.None).Returns(auction);

        var result = await fixture.Service.PlaceAsync(BuyerId, AuctionId, 110, CancellationToken.None);

        Assert.Equal(155, previousBuyer.Balance);
        Assert.Equal(0, previousBuyer.Hold);
        Assert.Equal(384, buyer.Balance);
        Assert.Equal(116, buyer.Hold);
        fixture.UserRepository.Received(1).Update(previousBuyer);
        fixture.UserRepository.Received(1).Update(buyer);
        fixture.BidRepository.Received(1).Add(result);
    }

    [Fact]
    public async Task GetAuctionHistoryAsync_ReturnsRepositoryResults()
    {
        var fixture = new Fixture();
        IReadOnlyList<Bid> bids = [new Bid { Amount = 120 }];
        fixture.BidRepository.GetByAuctionAsync(AuctionId, CancellationToken.None).Returns(bids);

        var result = await fixture.Service.GetAuctionHistoryAsync(AuctionId, CancellationToken.None);

        Assert.Same(bids, result);
        await fixture.BidRepository.Received(1).GetByAuctionAsync(AuctionId, CancellationToken.None);
    }

    private static Auction CreateActiveAuction() => new()
    {
        AuctionId = AuctionId,
        SellerUserId = SellerId,
        Title = "Auction",
        Description = "Test auction",
        StartDate = FixedTime.UtcDateTime.AddHours(-1),
        EndDate = FixedTime.UtcDateTime.AddHours(1),
        StartingPrice = 100,
        MinIncrement = 10,
    };

    private sealed class Fixture
    {
        public IAuctionRepository AuctionRepository { get; } = Substitute.For<IAuctionRepository>();
        public IBidRepository BidRepository { get; } = Substitute.For<IBidRepository>();
        public IUserRepository UserRepository { get; } = Substitute.For<IUserRepository>();
        public IAuctionEventStream EventStream { get; } = Substitute.For<IAuctionEventStream>();
        public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();
        public BidService Service { get; }

        public Fixture()
        {
            var timeProvider = Substitute.For<TimeProvider>();
            timeProvider.GetUtcNow().Returns(FixedTime);

            Service = new BidService(
                timeProvider, AuctionRepository, BidRepository, UserRepository, EventStream, UnitOfWork);
        }
    }
}
