using AuctionHouse.Business.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Data;

/// <summary>
/// Identity without roles: users, user claims, logins and tokens are mapped, role tables are not.
/// </summary>
public class ApplicationDbContext : IdentityUserContext<ApplicationUser, long>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Auction> Auctions => Set<Auction>();

    public DbSet<Bid> Bids => Set<Bid>();

    public DbSet<Media> Media => Set<Media>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<AuctionTag> AuctionTags => Set<AuctionTag>();

    public DbSet<ExternalPayment> ExternalPayments => Set<ExternalPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
