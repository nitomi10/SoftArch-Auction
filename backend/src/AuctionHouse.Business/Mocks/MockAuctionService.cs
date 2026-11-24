using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Services;
using Microsoft.AspNetCore.Identity;

namespace AuctionHouse.Business.Mocks;

public sealed class MockAuctionService(
    MockState state,
    UserManager<ApplicationUser> users,
    IAuctionEventStream events,
    TimeProvider timeProvider) : IAuctionService
{
    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public Task<IReadOnlyList<Auction>> SearchAsync(AuctionQuery query, CancellationToken cancellationToken)
    {
        var text = query.Text?.Trim() ?? "";
        bool HasTag(Auction auction, string tag) =>
            auction.AuctionTags.Any(at => string.Equals(at.Tag.Name, tag.Trim(), StringComparison.OrdinalIgnoreCase));
        lock (state.Gate)
        {
            var now = Now;
            state.SettleEnded(now);
            var auctions = state.Auctions.Where(auction =>
                (auction.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
                 || auction.Description.Contains(text, StringComparison.OrdinalIgnoreCase)
                 || (auction.Seller?.FullName.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false)
                 || auction.AuctionTags.Any(at => at.Tag.Name.Contains(text, StringComparison.OrdinalIgnoreCase)))
                && auction.CurrentPrice >= (query.MinPrice ?? decimal.MinValue)
                && auction.CurrentPrice <= (query.MaxPrice ?? decimal.MaxValue)
                && (query.Status is null || auction.GetStatus(now) == query.Status)
                && (query.Tags.Count == 0 || (query.TagMode == TagMatchMode.All
                    ? query.Tags.All(tag => HasTag(auction, tag))
                    : query.Tags.Any(tag => HasTag(auction, tag))))
                && (query.StartsAfter is not { } startsAfter || auction.StartDate >= startsAfter.ToUniversalTime())
                && (query.EndsBefore is not { } endsBefore || auction.EndDate <= endsBefore.ToUniversalTime()));

            IReadOnlyList<Auction> sorted = (query.Sort switch
            {
                AuctionSort.Newest => auctions.OrderByDescending(auction => auction.StartDate),
                AuctionSort.PriceAsc => auctions.OrderBy(auction => auction.CurrentPrice),
                AuctionSort.PriceDesc => auctions.OrderByDescending(auction => auction.CurrentPrice),
                _ => auctions
                    .OrderBy(auction => auction.GetStatus(now) is AuctionStatus.Closed or AuctionStatus.Cancelled)
                    .ThenBy(auction => auction.EndDate),
            }).ToList();
            return Task.FromResult(sorted);
        }
    }

    public Task<Auction?> GetByIdAsync(long auctionId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            state.SettleEnded(Now);
            return Task.FromResult(state.Auctions.SingleOrDefault(auction => auction.AuctionId == auctionId));
        }
    }

    public async Task<Auction> CreateAsync(
        long sellerUserId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken)
    {
        Validate(draft);
        var seller = await users.FindByIdAsync(sellerUserId.ToString()) ?? throw new NotFoundException("User not found.");
        lock (state.Gate)
        {
            draft.SellerUserId = sellerUserId;
            draft.AuctionId = state.NextId();
            draft.Seller = seller;
            SetTags(draft, tags);
            state.Auctions.Add(draft);
        }
        events.Publish(AuctionEvents.Created, draft.AuctionId);
        return draft;
    }

    public Task<Auction> UpdateAsync(
        long sellerUserId,
        long auctionId,
        Auction draft,
        IReadOnlyList<string> tags,
        CancellationToken cancellationToken)
    {
        Validate(draft);
        Auction auction;
        lock (state.Gate)
        {
            auction = Editable(sellerUserId, auctionId);
            auction.Title = draft.Title;
            auction.Description = draft.Description;
            auction.StartingPrice = draft.StartingPrice;
            auction.MinIncrement = draft.MinIncrement;
            auction.StartDate = draft.StartDate;
            auction.EndDate = draft.EndDate;
            SetTags(auction, tags);
        }
        events.Publish(AuctionEvents.Updated, auctionId);
        return Task.FromResult(auction);
    }

    public Task DeleteAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            state.Auctions.Remove(Editable(sellerUserId, auctionId));
        events.Publish(AuctionEvents.Deleted, auctionId);
        return Task.CompletedTask;
    }

    public Task TerminateAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            Active(sellerUserId, auctionId).Cancellation = true;
            state.SettleEnded(Now);
        }
        events.Publish(AuctionEvents.Cancelled, auctionId);
        return Task.CompletedTask;
    }

    public Task CloseEarlyAsync(long sellerUserId, long auctionId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            Active(sellerUserId, auctionId).EarlyCompletion = true;
            state.SettleEnded(Now);
        }
        events.Publish(AuctionEvents.Closed, auctionId);
        return Task.CompletedTask;
    }

    public Task PrepareForUserDeletionAsync(long userId, CancellationToken cancellationToken)
    {
        List<long> deletedAuctionIds = [];
        List<long> cancelledAuctionIds = [];
        var now = Now;
        lock (state.Gate)
        {
            if (state.Auctions.Any(auction =>
                    auction.GetStatus(now) == AuctionStatus.Active
                    && auction.Bids.Any(bid => bid.BuyerUserId == userId)))
                throw new ConflictException("Your account cannot be deleted while you have bids on active auctions.");

            foreach (var auction in state.Auctions.Where(auction => auction.SellerUserId == userId).ToList())
            {
                switch (auction.GetStatus(now))
                {
                    case AuctionStatus.Upcoming:
                        state.Auctions.Remove(auction);
                        deletedAuctionIds.Add(auction.AuctionId);
                        break;
                    case AuctionStatus.Active:
                        auction.Cancellation = true;
                        cancelledAuctionIds.Add(auction.AuctionId);
                        break;
                }
            }

            state.SettleEnded(now);
            foreach (var auction in state.Auctions)
            {
                if (auction.SellerUserId == userId)
                {
                    auction.SellerUserId = null;
                    auction.Seller = null;
                }

                foreach (var bid in auction.Bids.Where(bid => bid.BuyerUserId == userId))
                {
                    bid.BuyerUserId = null;
                    bid.Buyer = null;
                }
            }
        }

        foreach (var auctionId in deletedAuctionIds)
            events.Publish(AuctionEvents.Deleted, auctionId);
        foreach (var auctionId in cancelledAuctionIds)
            events.Publish(AuctionEvents.Cancelled, auctionId);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Auction>> GetBySellerAsync(long sellerUserId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            state.SettleEnded(Now);
            IReadOnlyList<Auction> result = state.Auctions.Where(auction => auction.SellerUserId == sellerUserId).ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<Auction>> GetByBidderAsync(long bidderUserId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            state.SettleEnded(Now);
            IReadOnlyList<Auction> result = state.Auctions
                .Where(auction => auction.Bids.Any(bid => bid.BuyerUserId == bidderUserId))
                .ToList();
            return Task.FromResult(result);
        }
    }

    public async Task<Media> AddImageAsync(
        long sellerUserId,
        long auctionId,
        Stream image,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await image.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length is 0 or > 5 * 1024 * 1024)
            throw new ValidationException("Images must be PNG files of at most 5 MB.");

        Media media;
        lock (state.Gate)
        {
            media = new Media
            {
                MediaId = state.NextId(),
                AuctionId = auctionId,
                BlobId = $"data:image/png;base64,{Convert.ToBase64String(buffer.ToArray())}",
            };
            Editable(sellerUserId, auctionId).Media.Add(media);
        }
        events.Publish(AuctionEvents.Updated, auctionId);
        return media;
    }

    public Task RemoveImageAsync(long sellerUserId, long auctionId, long imageId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
        {
            var auction = Editable(sellerUserId, auctionId);
            var media = auction.Media.FirstOrDefault(media => media.MediaId == imageId)
                ?? throw new NotFoundException("Image not found.");
            auction.Media.Remove(media);
        }
        events.Publish(AuctionEvents.Updated, auctionId);
        return Task.CompletedTask;
    }

    public Task FinalizeExpiredAuctionsAsync(CancellationToken cancellationToken)
    {
        lock (state.Gate)
            state.SettleEnded(Now);
        return Task.CompletedTask;
    }

    private Auction Owned(long sellerUserId, long auctionId)
    {
        var auction = state.Find(auctionId);
        if (auction.SellerUserId != sellerUserId)
            throw new UnauthorizedAccessException("Only the seller can change this auction.");
        return auction;
    }

    private Auction Editable(long sellerUserId, long auctionId)
    {
        var auction = Owned(sellerUserId, auctionId);
        if (auction.GetStatus(Now) != AuctionStatus.Upcoming)
            throw new ConflictException("Auctions can only be changed before they start.");
        return auction;
    }

    private Auction Active(long sellerUserId, long auctionId)
    {
        var auction = Owned(sellerUserId, auctionId);
        if (auction.GetStatus(Now) != AuctionStatus.Active)
            throw new ConflictException("Only active auctions can be closed or cancelled.");
        return auction;
    }

    private void Validate(Auction draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Title) || string.IsNullOrWhiteSpace(draft.Description))
            throw new ValidationException("Add a title and a description.");
        if (draft.StartingPrice < 0 || draft.MinIncrement < 1)
            throw new ValidationException("Prices must be positive.");
        if (draft.StartDate <= Now || draft.EndDate <= draft.StartDate)
            throw new ValidationException("Choose a future start time and an end time after it.");
    }

    private static void SetTags(Auction auction, IEnumerable<string> tags)
    {
        auction.AuctionTags.Clear();
        foreach (var tag in tags.Select(tag => tag.Trim()).Where(tag => tag.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
            auction.AuctionTags.Add(new AuctionTag { Tag = new Tag { Name = tag } });
    }
}
