using AuctionHouse.Business.Dtos;
using AuctionHouse.Business.Entities;

namespace AuctionHouse.Business.Mapping;

public static class AuctionMappingExtensions
{
    public static AuctionSummaryDto ToSummaryDto(this Auction auction) =>
        throw new NotImplementedException();

    public static AuctionDetailsDto ToDetailsDto(this Auction auction, DateTime now) =>
        throw new NotImplementedException();

    public static Auction ToEntity(this CreateAuctionDto request, long sellerUserId) =>
        throw new NotImplementedException();
}
