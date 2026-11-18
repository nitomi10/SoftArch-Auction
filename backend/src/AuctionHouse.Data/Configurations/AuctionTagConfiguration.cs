using AuctionHouse.Business.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Data.Configurations;

public sealed class AuctionTagConfiguration : IEntityTypeConfiguration<AuctionTag>
{
    public void Configure(EntityTypeBuilder<AuctionTag> builder)
    {
        builder.ToTable("auction_tags");
        builder.HasKey(at => new { at.AuctionId, at.TagId });
        builder.Property(at => at.AuctionId).HasColumnName("auction_id");
        builder.Property(at => at.TagId).HasColumnName("tag_id");

        builder.HasOne(at => at.Auction)
            .WithMany(a => a.AuctionTags)
            .HasForeignKey(at => at.AuctionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(at => at.Tag)
            .WithMany(t => t.AuctionTags)
            .HasForeignKey(at => at.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(at => at.TagId);
    }
}
