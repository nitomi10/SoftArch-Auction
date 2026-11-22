namespace AuctionHouse.Business.Entities;

public static class AuctionFinancialRules
{
    private const decimal BuyerFeeRate = 0.05m;

    public static decimal ReservedAmount(decimal bidAmount) =>
        bidAmount + Math.Ceiling(bidAmount * BuyerFeeRate);
}
