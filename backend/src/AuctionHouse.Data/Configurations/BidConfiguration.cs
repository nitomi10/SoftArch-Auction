using AuctionHouse.Business.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Data.Configurations;

public sealed class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.ToTable("bids");
        builder.HasKey(bid => bid.BidId);
        builder.Property(bid => bid.BidId).HasColumnName("bid_id").ValueGeneratedOnAdd();
        builder.Property(bid => bid.BuyerUserId).HasColumnName("buyer_user_id").IsRequired();
        builder.Property(bid => bid.AuctionId).HasColumnName("auction_id").IsRequired();
        builder.Property(bid => bid.Amount).HasColumnName("amount").HasPrecision(18, 2);
        builder.Property(bid => bid.PlacedAt).HasColumnName("placed_at").IsRequired();

        builder.HasOne(bid => bid.Buyer)
            .WithMany(user => user.Bids)
            .HasForeignKey(bid => bid.BuyerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(bid => bid.Auction)
            .WithMany(auction => auction.Bids)
            .HasForeignKey(bid => bid.AuctionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(bid => bid.BuyerUserId);
        builder.HasIndex(bid => bid.AuctionId);
        builder.ToTable(table => table.HasCheckConstraint("ck_bids_amount_nonnegative", "\"amount\" >= 0"));
    }
}
