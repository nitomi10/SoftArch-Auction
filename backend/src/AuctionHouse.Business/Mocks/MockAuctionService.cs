using System.ComponentModel.DataAnnotations;
using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;
using AuctionHouse.Business.Exceptions;
using AuctionHouse.Business.Mapping;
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

    public Task<IReadOnlyList<AuctionDto>> SearchAsync(
        AuctionFilterDto filter,
        long? viewerUserId,
        CancellationToken cancellationToken)
    {
        var q = filter.Q?.Trim() ?? "";
        bool HasTag(AuctionDto auction, string tag) => auction.Tags.Contains(tag.Trim(), StringComparer.OrdinalIgnoreCase);
        lock (state.Gate)
        {
            var auctions = List(state.Auctions, viewerUserId).Where(auction =>
                (auction.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                 || auction.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
                 || auction.Tags.Any(tag => tag.Contains(q, StringComparison.OrdinalIgnoreCase)))
                && auction.CurrentPrice >= (filter.MinPrice ?? decimal.MinValue)
                && auction.CurrentPrice <= (filter.MaxPrice ?? decimal.MaxValue)
                && (filter.Status is null || auction.Status == filter.Status)
                && (filter.Tags.Length == 0 || (filter.TagMode == TagMatchMode.All
                    ? filter.Tags.All(tag => HasTag(auction, tag))
                    : filter.Tags.Any(tag => HasTag(auction, tag))))
                && (filter.StartsAfter is not { } startsAfter || auction.StartsAt >= startsAfter.ToUniversalTime())
                && (filter.EndsBefore is not { } endsBefore || auction.EndsAt <= endsBefore.ToUniversalTime()));

            IReadOnlyList<AuctionDto> sorted = (filter.Sort switch
            {
                AuctionSort.Newest => auctions.OrderByDescending(auction => auction.StartsAt),
                AuctionSort.PriceAsc => auctions.OrderBy(auction => auction.CurrentPrice),
                AuctionSort.PriceDesc => auctions.OrderByDescending(auction => auction.CurrentPrice),
                _ => auctions
                    .OrderBy(auction => auction.Status is AuctionStatus.Closed or AuctionStatus.Cancelled)
                    .ThenBy(auction => auction.EndsAt),
            }).ToList();
            return Task.FromResult(sorted);
        }
    }

    public Task<AuctionDto?> GetByIdAsync(long auctionId, long? viewerUserId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult(List(state.Auctions.Where(auction => auction.AuctionId == auctionId), viewerUserId)
                .SingleOrDefault());
    }

    public async Task<AuctionDto> CreateAsync(long sellerUserId, AuctionInputDto request, CancellationToken cancellationToken)
    {
        Validate(request);
        var seller = await users.FindByIdAsync(sellerUserId.ToString()) ?? throw new NotFoundException("User not found.");
        AuctionDto result;
        lock (state.Gate)
        {
            var auction = request.ToEntity(sellerUserId);
            auction.AuctionId = state.NextId();
            auction.Seller = seller;
            SetTags(auction, request.Tags);
            state.Auctions.Add(auction);
            result = auction.ToDto(sellerUserId, Now, MockState.ImageUrl);
        }
        events.Publish(AuctionEvents.Created, result.Id);
        return result;
    }

    public Task<AuctionDto> UpdateAsync(
        long sellerUserId,
        long auctionId,
        AuctionInputDto request,
        CancellationToken cancellationToken)
    {
        Validate(request);
        AuctionDto result;
        lock (state.Gate)
        {
            var auction = Editable(sellerUserId, auctionId);
            request.ApplyTo(auction);
            SetTags(auction, request.Tags);
            result = auction.ToDto(sellerUserId, Now, MockState.ImageUrl);
        }
        events.Publish(AuctionEvents.Updated, auctionId);
        return Task.FromResult(result);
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

    public Task<IReadOnlyList<AuctionDto>> GetBySellerAsync(long sellerUserId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult(List(state.Auctions.Where(auction => auction.SellerUserId == sellerUserId), sellerUserId));
    }

    public Task<IReadOnlyList<AuctionDto>> GetByBidderAsync(long bidderUserId, CancellationToken cancellationToken)
    {
        lock (state.Gate)
            return Task.FromResult(List(
                state.Auctions.Where(auction => auction.Bids.Any(bid => bid.BuyerUserId == bidderUserId)),
                bidderUserId));
    }

    public async Task<AuctionImageDto> AddImageAsync(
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
        return media.ToDto(MockState.ImageUrl);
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

    private IReadOnlyList<AuctionDto> List(IEnumerable<Auction> auctions, long? viewerUserId)
    {
        var now = Now;
        state.SettleEnded(now);
        return auctions.Select(auction => auction.ToDto(viewerUserId, now, MockState.ImageUrl)).ToList();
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

    private void Validate(AuctionInputDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Description))
            throw new ValidationException("Add a title and a description.");
        if (request.StartingPrice < 0 || request.BidIncrement < 1)
            throw new ValidationException("Prices must be positive.");
        if (request.StartsAt <= Now || request.EndsAt <= request.StartsAt)
            throw new ValidationException("Choose a future start time and an end time after it.");
    }

    private static void SetTags(Auction auction, IEnumerable<string> tags)
    {
        auction.AuctionTags.Clear();
        foreach (var tag in tags.Select(tag => tag.Trim()).Where(tag => tag.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
            auction.AuctionTags.Add(new AuctionTag { Tag = new Tag { Name = tag } });
    }
}
