using AuctionHouse.Api.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Api.Database.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.UserId);
        builder.Property(user => user.UserId).HasColumnName("user_id").ValueGeneratedOnAdd();
        builder.Property(user => user.FullName).HasColumnName("fullname").HasMaxLength(200).IsRequired();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
        builder.Property(user => user.Password).HasColumnName("password").IsRequired();
        builder.Property(user => user.Balance).HasColumnName("balance").HasPrecision(18, 2);
        builder.Property(user => user.Hold).HasColumnName("hold").HasPrecision(18, 2);

        builder.HasIndex(user => user.Email).IsUnique();
        builder.ToTable(table => table.HasCheckConstraint("ck_users_balance_nonnegative", "\"balance\" >= 0"));
        builder.ToTable(table => table.HasCheckConstraint("ck_users_hold_nonnegative", "\"hold\" >= 0"));
    }
}
