using AuctionHouse.Business.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Data.Configurations;

public sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("tags");
        builder.HasKey(tag => tag.TagId);
        builder.Property(tag => tag.TagId).HasColumnName("tag_id").ValueGeneratedOnAdd();
        builder.Property(tag => tag.Name).HasColumnName("name").HasMaxLength(100).IsRequired();

        // A 100-character name made only of "&" normalizes to 399 characters.
        builder.Property(tag => tag.NormalizedName).HasColumnName("normalized_name").HasMaxLength(400).IsRequired();

        builder.HasIndex(tag => tag.NormalizedName).IsUnique();
    }
}
