using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Organization.Infrastructure.Data.Entities;

namespace Wallet.Organization.Infrastructure.Data.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.TransactionId).IsRequired();

        builder.Property(p => p.Amount).HasPrecision(18, 2).IsRequired();

        builder
            .Property(p => p.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .IsFixedLength()
            .HasDefaultValue("BRL");

        builder.Property(p => p.Installment);

        builder
            .HasOne(p => p.BankInfo)
            .WithOne(b => b.Payment)
            .HasForeignKey<Bank>(b => b.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
