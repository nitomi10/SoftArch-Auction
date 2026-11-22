using AuctionHouse.Business.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Data.Configurations;

public sealed class AuctionConfiguration : IEntityTypeConfiguration<Auction>
{
    public void Configure(EntityTypeBuilder<Auction> builder)
    {
        builder.ToTable("auctions");
        builder.HasKey(auction => auction.AuctionId);
        builder.Property(auction => auction.AuctionId).HasColumnName("auction_id").ValueGeneratedOnAdd();
        builder.Property(auction => auction.SellerUserId).HasColumnName("seller_user_id").IsRequired();
        builder.Property(auction => auction.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(auction => auction.Description).HasColumnName("description").IsRequired();
        builder.Property(auction => auction.StartDate).HasColumnName("start_date").IsRequired();
        builder.Property(auction => auction.EndDate).HasColumnName("end_date").IsRequired();
        builder.Property(auction => auction.StartingPrice).HasColumnName("starting_price").HasPrecision(18, 2);
        builder.Property(auction => auction.MinIncrement).HasColumnName("min_increment").HasPrecision(18, 2);
        builder.Property(auction => auction.Cancellation).HasColumnName("cancellation");
        builder.Property(auction => auction.EarlyCompletion).HasColumnName("early_completion");
        builder.Property(auction => auction.SettledAt)
            .HasColumnName("settled_at")
            .IsConcurrencyToken();

        builder.HasOne(auction => auction.Seller)
            .WithMany(user => user.Auctions)
            .HasForeignKey(auction => auction.SellerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(auction => auction.SellerUserId);
        builder.HasIndex(auction => auction.StartDate);
        builder.HasIndex(auction => auction.EndDate);
        builder.ToTable(table => table.HasCheckConstraint("ck_auctions_dates", "\"end_date\" > \"start_date\""));
        builder.ToTable(table => table.HasCheckConstraint("ck_auctions_starting_price", "\"starting_price\" >= 0"));
        builder.ToTable(table => table.HasCheckConstraint("ck_auctions_min_increment", "\"min_increment\" > 0"));
    }
}
