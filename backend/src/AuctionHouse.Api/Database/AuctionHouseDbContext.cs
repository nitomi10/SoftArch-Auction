using AuctionHouse.Api.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuctionHouse.Api.Database;

public sealed class AuctionHouseDbContext(DbContextOptions<AuctionHouseDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Auction> Auctions => Set<Auction>();

    public DbSet<Bid> Bids => Set<Bid>();

    public DbSet<Media> Media => Set<Media>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuctionHouseDbContext).Assembly);
    }
}
