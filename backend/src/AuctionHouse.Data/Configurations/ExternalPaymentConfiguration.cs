using AuctionHouse.Business.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuctionHouse.Data.Configurations;

public sealed class ExternalPaymentConfiguration : IEntityTypeConfiguration<ExternalPayment>
{
    public void Configure(EntityTypeBuilder<ExternalPayment> builder)
    {
        builder.ToTable("external_payments");
        builder.HasKey(ep => ep.PaymentId);
        builder.Property(ep => ep.PaymentId).HasColumnName("payment_id").ValueGeneratedOnAdd();
        builder.Property(ep => ep.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(ep => ep.Type)
            .HasColumnName("type")
            .HasMaxLength(20)
            .HasConversion(
                type => type.ToString().ToUpperInvariant(),
                value => Enum.Parse<ExternalPaymentType>(value, ignoreCase: true))
            .IsRequired();
        builder.Property(ep => ep.Amount).HasColumnName("amount").HasPrecision(18, 2);
        builder.Property(ep => ep.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasOne(ep => ep.User)
            .WithMany(u => u.ExternalPayments)
            .HasForeignKey(ep => ep.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ep => ep.UserId);
        builder.ToTable(table => table.HasCheckConstraint("ck_external_payments_amount_positive", "\"amount\" > 0"));
    }
}
