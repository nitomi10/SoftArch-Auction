using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace AuctionHouse.Business.Mocks;

// In-memory stand-ins for the business services, enabled with UseMockServices=true so the frontend
// can be integration-tested (frontend/tests/live.test.ts) without PostgreSQL or object storage.
// Accounts are real Identity users in the in-memory database; everything else lives in MockState.

/// <summary>Shared state of the mock services. Hold <see cref="Gate"/> while reading or writing.</summary>
public sealed class MockState
{
    /// <summary>Password of the seeded accounts; it satisfies Identity's default password rules.</summary>
    public const string SeedPassword = "Mock-Password-1";
    public const string BuyerEmail = "buyer@example.com";
    public const string SellerEmail = "seller@example.com";
    private const long BuyerId = 1;
    private const long SellerId = 2;

    private long _lastId = 100;

    public MockState(TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var seller = new ApplicationUser { Id = SellerId, FullName = "Mira Studio" };
        Seed(seller, 1, "Oak & linen armchair", "Solid oak frame with washed linen upholstery.", "Furniture", now.AddHours(-2), now.AddDays(1));
        Seed(seller, 2, "Evening light - framed print", "Terracotta and sage, in a natural oak frame.", "Art & objects", now.AddDays(1), now.AddDays(3));
        Seed(seller, 3, "Collected design classics", "Five volumes on architecture and typography.", "Books", now.AddDays(-4), now.AddDays(-2));
        Balances[BuyerId] = new Balance(200_000, 0);
    }

    /// <summary>Creates the buyer and the seller of the sample auctions as Identity users.</summary>
    public static async Task SeedAccountsAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (id, fullName, email) in new[] { (BuyerId, "Alex Morgan", BuyerEmail), (SellerId, "Mira Studio", SellerEmail) })
        {
            var result = await users.CreateAsync(
                new ApplicationUser { Id = id, FullName = fullName, UserName = email, Email = email },
                SeedPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }

    public object Gate { get; } = new();

    public List<Auction> Auctions { get; } = [];

    public Dictionary<long, Balance> Balances { get; } = [];

    public List<ExternalPayment> Payments { get; } = [];

    /// <summary>Auctions whose leading bid has been paid out or released.</summary>
    private HashSet<long> Settled { get; } = [];

    public long NextId() => ++_lastId;

    /// <summary>The bid plus the 5% buyer fee, rounded up to whole HUF.</summary>
    public static decimal Reserved(decimal amount) => amount + Math.Ceiling(amount * 0.05m);

    public Auction Find(long auctionId) =>
        Auctions.Find(auction => auction.AuctionId == auctionId) ?? throw new NotFoundException("Auction not found.");

    public Balance Adjust(long userId, decimal available, decimal locked)
    {
        var balance = Balances.GetValueOrDefault(userId, new Balance(0, 0));
        return Balances[userId] = new Balance(balance.Available + available, balance.Locked + locked);
    }

    /// <summary>Pays the seller or refunds the leader once an auction has ended or was cancelled.</summary>
    public void SettleEnded(DateTime now)
    {
        foreach (var auction in Auctions.Where(auction =>
                     auction.GetStatus(now) is AuctionStatus.Closed or AuctionStatus.Cancelled
                     && Settled.Add(auction.AuctionId)))
        {
            if (auction.Bids.MaxBy(bid => bid.Amount) is not { } leader)
                continue;
            var reserved = Reserved(leader.Amount);
            if (leader.BuyerUserId is { } buyerUserId)
                Adjust(buyerUserId, auction.Cancellation ? reserved : 0, -reserved);
            if (!auction.Cancellation && auction.SellerUserId is { } sellerUserId)
                Adjust(sellerUserId, leader.Amount, 0);
        }
    }

    private void Seed(ApplicationUser seller, long id, string title, string description, string tag, DateTime start, DateTime end)
    {
        var auction = new Auction
        {
            AuctionId = id,
            SellerUserId = seller.Id,
            Title = title,
            Description = description,
            StartingPrice = 10_000,
            MinIncrement = 1_000,
            StartDate = start,
            EndDate = end,
            Seller = seller,
        };
        auction.AuctionTags.Add(new AuctionTag { Tag = new Tag { Name = tag } });
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='640' height='480'><rect width='640' height='480' fill='#d7c3a5'/></svg>";
        auction.Media.Add(new Media { MediaId = id, AuctionId = id, BlobId = $"data:image/svg+xml,{Uri.EscapeDataString(svg)}" });
        Auctions.Add(auction);
    }
}
