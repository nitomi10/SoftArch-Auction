namespace AuctionHouse.Business.Entities;

/// <summary>A user's funds: <see cref="Available"/> to bid with, plus <see cref="Locked"/> held by active bids.</summary>
public sealed record Balance(decimal Available, decimal Locked);
