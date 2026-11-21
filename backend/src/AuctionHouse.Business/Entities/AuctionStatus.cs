namespace AuctionHouse.Business.Entities;

/// <summary>The lifecycle state of an auction, derived from its dates and flags.</summary>
public enum AuctionStatus
{
    Upcoming,
    Active,
    Closed,
    Cancelled
}
