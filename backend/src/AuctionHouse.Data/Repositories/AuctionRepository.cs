using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Repositories;
using AuctionHouse.Business.Rules;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data.Repositories;

public sealed class AuctionRepository : IAuctionRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AuctionRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private IQueryable<Auction> WithListDetails() =>
        _dbContext.Auctions
            .Include(auction => auction.Seller)
            .Include(auction => auction.Bids)
            .Include(auction => auction.Media)
            .Include(auction => auction.AuctionTags).ThenInclude(at => at.Tag)
            .AsSplitQuery();

    private IQueryable<Auction> WithDetails() =>
        WithListDetails().Include(auction => auction.Bids).ThenInclude(bid => bid.Buyer);

    public Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken) =>
        WithDetails().FirstOrDefaultAsync(auction => auction.AuctionId == auctionId, cancellationToken);

    public async Task<IReadOnlyList<Auction>> SearchAsync(
        AuctionQuery filter,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var query = WithListDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var q = filter.Text.Trim().ToLower();
            var tagText = ListingRules.NormalizeTag(filter.Text);
            query = query.Where(auction =>
                auction.Title.ToLower().Contains(q)
                || auction.Description.ToLower().Contains(q)
                || (auction.Seller != null && auction.Seller.FullName.ToLower().Contains(q))
                || auction.AuctionTags.Any(at => at.Tag.NormalizedName.Contains(tagText)));
        }

        if (filter.MinPrice is { } minPrice)
            query = query.Where(auction =>
                (auction.Bids.Max(bid => (decimal?)bid.Amount) ?? auction.StartingPrice) >= minPrice);
        if (filter.MaxPrice is { } maxPrice)
            query = query.Where(auction =>
                (auction.Bids.Max(bid => (decimal?)bid.Amount) ?? auction.StartingPrice) <= maxPrice);

        query = filter.Status switch
        {
            AuctionStatus.Cancelled => query.Where(auction => auction.Cancellation),
            AuctionStatus.Closed => query.Where(auction =>
                !auction.Cancellation && (auction.EarlyCompletion || auction.EndDate <= now)),
            AuctionStatus.Upcoming => query.Where(auction =>
                !auction.Cancellation && !auction.EarlyCompletion && auction.StartDate > now),
            AuctionStatus.Active => query.Where(auction =>
                !auction.Cancellation && !auction.EarlyCompletion
                && auction.StartDate <= now && auction.EndDate > now),
            _ => query,
        };

        var tags = filter.Tags.Select(ListingRules.NormalizeTag).ToList();
        if (tags.Count > 0 && filter.TagMode == TagMatchMode.All)
        {
            foreach (var tag in tags)
                query = query.Where(auction => auction.AuctionTags.Any(at => at.Tag.NormalizedName == tag));
        }
        else if (tags.Count > 0)
        {
            query = query.Where(auction => auction.AuctionTags.Any(at => tags.Contains(at.Tag.NormalizedName)));
        }

        if (filter.StartsAfter is { } startsAfter)
            query = query.Where(auction => auction.StartDate >= startsAfter.ToUniversalTime());
        if (filter.EndsBefore is { } endsBefore)
            query = query.Where(auction => auction.EndDate <= endsBefore.ToUniversalTime());

        IOrderedQueryable<Auction> ordered = filter.Sort switch
        {
            AuctionSort.Newest => query.OrderByDescending(auction => auction.StartDate),
            AuctionSort.PriceAsc => query.OrderBy(auction =>
                auction.Bids.Max(bid => (decimal?)bid.Amount) ?? auction.StartingPrice),
            AuctionSort.PriceDesc => query.OrderByDescending(auction =>
                auction.Bids.Max(bid => (decimal?)bid.Amount) ?? auction.StartingPrice),
            // Ending: open auctions before finished ones, each group by end time.
            _ => query
                .OrderBy(auction => auction.Cancellation || auction.EarlyCompletion || auction.EndDate <= now)
                .ThenBy(auction => auction.EndDate),
        };

        return await ordered.ThenBy(auction => auction.AuctionId).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Auction>> GetBySellerAsync(
        long sellerUserId,
        CancellationToken cancellationToken) =>
        await WithListDetails().AsNoTracking()
            .Where(auction => auction.SellerUserId == sellerUserId)
            .OrderByDescending(auction => auction.StartDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Auction>> GetByBidderAsync(
        long bidderUserId,
        CancellationToken cancellationToken) =>
        await WithListDetails().AsNoTracking()
            .Where(auction => auction.Bids.Any(bid => bid.BuyerUserId == bidderUserId))
            .OrderBy(auction => auction.EndDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<long>> GetExpiredOpenIdsAsync(
        DateTime now,
        int take,
        CancellationToken cancellationToken) =>
        await _dbContext.Auctions
            .Where(auction =>
                !auction.Cancellation
                && !auction.EarlyCompletion
                && auction.SettledAt == null
                && auction.EndDate <= now)
            .OrderBy(auction => auction.EndDate)
            .Select(auction => auction.AuctionId)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task LockAsync(long auctionId, CancellationToken cancellationToken) =>
        await _dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM auctions WHERE auction_id = {auctionId} FOR UPDATE",
            cancellationToken);

    public void Add(Auction auction) => _dbContext.Auctions.Add(auction);

    public void Update(Auction auction) => _dbContext.Auctions.Update(auction);

    public void Delete(Auction auction) => _dbContext.Auctions.Remove(auction);
}
