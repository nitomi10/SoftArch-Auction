using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Mapping;

public static class AuctionMappingExtensions
{
    /// <summary>Expects seller, bids, media and tags to be loaded.</summary>
    public static AuctionDto ToDto(
        this Auction auction,
        long? viewerUserId,
        DateTime now,
        Func<string, string> imageUrl)
    {
        var leader = auction.Bids.MaxBy(bid => bid.Amount);
        return new AuctionDto(
            auction.AuctionId,
            auction.SellerUserId,
            auction.Seller.FullName,
            auction.Title,
            auction.Description,
            auction.StartingPrice,
            auction.MinIncrement,
            leader?.Amount ?? auction.StartingPrice,
            auction.StartDate,
            auction.EndDate,
            auction.GetStatus(now),
            auction.AuctionTags.Select(at => at.Tag.Name).Order().ToList(),
            auction.Media.Select(media => media.ToDto(imageUrl)).ToList(),
            auction.Bids.Count,
            viewerUserId is not null && leader?.BuyerUserId == viewerUserId);
    }

    public static AuctionStatus GetStatus(this Auction auction, DateTime now) =>
        auction.Cancellation ? AuctionStatus.Cancelled
        : auction.EarlyCompletion || auction.EndDate <= now ? AuctionStatus.Closed
        : auction.StartDate > now ? AuctionStatus.Upcoming
        : AuctionStatus.Active;

    public static AuctionImageDto ToDto(this Media media, Func<string, string> imageUrl) =>
        new(media.MediaId, imageUrl(media.BlobId));

    public static BidDto ToDto(this Bid bid, long? viewerUserId) =>
        new(bid.BidId, bid.Amount, bid.PlacedAt, bid.BuyerUserId == viewerUserId);

    /// <summary>Copies scalar fields; tags are resolved by the service.</summary>
    public static Auction ToEntity(this AuctionInputDto input, long sellerUserId)
    {
        var auction = new Auction { SellerUserId = sellerUserId, Title = input.Title, Description = input.Description };
        input.ApplyTo(auction);
        return auction;
    }

    public static void ApplyTo(this AuctionInputDto input, Auction auction)
    {
        auction.Title = input.Title;
        auction.Description = input.Description;
        auction.StartingPrice = input.StartingPrice;
        auction.MinIncrement = input.BidIncrement;
        auction.StartDate = input.StartsAt;
        auction.EndDate = input.EndsAt;
    }
}
