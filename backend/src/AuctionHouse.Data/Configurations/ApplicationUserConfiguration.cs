using AuctionHouse.Business.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Data.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("users");
        builder.Property(user => user.Id).HasColumnName("user_id");
        builder.Property(user => user.FullName).HasColumnName("fullname").HasMaxLength(200).IsRequired();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
        builder.Property(user => user.Balance).HasColumnName("balance").HasPrecision(18, 2);
        builder.Property(user => user.Hold).HasColumnName("hold").HasPrecision(18, 2);

        builder.HasIndex(user => user.Email).IsUnique();
        builder.ToTable(table => table.HasCheckConstraint("ck_users_balance_nonnegative", "\"balance\" >= 0"));
        builder.ToTable(table => table.HasCheckConstraint("ck_users_hold_nonnegative", "\"hold\" >= 0"));
    }
}
