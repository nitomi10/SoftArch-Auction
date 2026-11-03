namespace AuctionHouse.Api.Database.Entities;

public sealed class User
{
    public long UserId { get; set; }

    public required string FullName { get; set; }

    public required string Email { get; set; }

    public required string Password { get; set; }

    public decimal Balance { get; set; }

    public decimal Hold { get; set; }

    public ICollection<Auction> Auctions { get; } = [];

    public ICollection<Bid> Bids { get; } = [];
}
