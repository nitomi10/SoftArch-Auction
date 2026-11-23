using AuctionHouse.Api.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Api.Mapping;

/// <summary>
/// Maps business entities to the wire contracts the frontend expects. This lives in the presentation
/// layer because it owns HTTP concerns: media URLs and viewer-relative projections such as
/// <see cref="AuctionDto.IsLeading"/> and <see cref="BidDto.IsMine"/>.
/// </summary>
public static class AuctionMappingExtensions
{
    /// <summary>Expects seller, bids, media and tags to be loaded.</summary>
    public static AuctionDto ToDto(
        this Auction auction,
        long? viewerUserId,
        DateTime now,
        Func<string, string> imageUrl) =>
        new(
            auction.AuctionId,
            auction.SellerUserId,
            auction.Seller?.FullName ?? "Deleted account",
            auction.Title,
            auction.Description,
            auction.StartingPrice,
            auction.MinIncrement,
            auction.CurrentPrice,
            auction.StartDate,
            auction.EndDate,
            auction.GetStatus(now),
            auction.AuctionTags.Select(at => at.Tag.Name).Order().ToList(),
            auction.Media.Select(media => media.ToDto(imageUrl)).ToList(),
            auction.Bids.Count,
            viewerUserId is not null && auction.Leader?.BuyerUserId == viewerUserId);

    public static AuctionImageDto ToDto(this Media media, Func<string, string> imageUrl) =>
        new(media.MediaId, imageUrl(media.BlobId));

    public static BidDto ToDto(this Bid bid, long? viewerUserId) =>
        new(bid.BidId, bid.Amount, bid.PlacedAt, bid.BuyerUserId == viewerUserId);

    public static ListingSuggestionDto ToDto(this ListingSuggestion suggestion) =>
        new(suggestion.Title, suggestion.Description, suggestion.Tags);

    public static AuctionNotificationDto ToDto(this AuctionNotification notification) =>
        new(notification.Id, notification.Type, notification.AuctionId);

    /// <summary>Builds an auction draft entity from the request body; the service assigns ids and the seller.</summary>
    public static Auction ToEntity(this AuctionInputDto input) =>
        new()
        {
            Title = input.Title ?? "",
            Description = input.Description ?? "",
            StartingPrice = input.StartingPrice,
            MinIncrement = input.BidIncrement,
            StartDate = input.StartsAt,
            EndDate = input.EndsAt,
        };

    public static AuctionQuery ToQuery(this AuctionFilterDto filter) =>
        new()
        {
            Text = filter.Q,
            MinPrice = filter.MinPrice,
            MaxPrice = filter.MaxPrice,
            Status = filter.Status,
            Tags = filter.Tags,
            TagMode = filter.TagMode,
            StartsAfter = filter.StartsAfter,
            EndsBefore = filter.EndsBefore,
            Sort = filter.Sort,
        };
}
