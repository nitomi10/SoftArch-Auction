using Microsoft.AspNetCore.Identity;

namespace AuctionHouse.Business.Entities;

public sealed class ApplicationUser : IdentityUser<long>
{
    public string FullName { get; set; } = string.Empty;

    public decimal Balance { get; set; }

    public decimal Hold { get; set; }

    public ICollection<Auction> Auctions { get; } = [];

    public ICollection<Bid> Bids { get; } = [];

    public ICollection<ExternalPayment> ExternalPayments { get; } = [];
}
