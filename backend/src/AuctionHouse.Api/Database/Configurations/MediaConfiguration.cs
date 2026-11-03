using AuctionHouse.Api.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Api.Database.Configurations;

public sealed class MediaConfiguration : IEntityTypeConfiguration<Media>
{
    public void Configure(EntityTypeBuilder<Media> builder)
    {
        builder.ToTable("media");
        builder.HasKey(media => media.MediaId);
        builder.Property(media => media.MediaId).HasColumnName("media_id").ValueGeneratedOnAdd();
        builder.Property(media => media.AuctionId).HasColumnName("auction_id").IsRequired();
        builder.Property(media => media.BlobId).HasColumnName("blob_id").IsRequired();

        builder.HasOne(media => media.Auction)
            .WithMany(auction => auction.Media)
            .HasForeignKey(media => media.AuctionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(media => media.AuctionId);
    }
}
