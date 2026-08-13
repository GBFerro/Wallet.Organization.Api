using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Organization.Infrastructure.Data.Entities;

namespace Wallet.Organization.Infrastructure.Data.Configurations;

public sealed class RefreshTokenSessionConfiguration
    : IEntityTypeConfiguration<RefreshTokenSession>
{
    private const int Sha256HexLength = 64;

    public void Configure(EntityTypeBuilder<RefreshTokenSession> builder)
    {
        builder.ToTable("RefreshTokenSessions");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder
            .Property(s => s.TokenHash)
            .IsRequired()
            .HasMaxLength(Sha256HexLength)
            .IsFixedLength();

        builder.Property(s => s.UserId).IsRequired();
        builder.Property(s => s.SessionId).IsRequired();
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.ExpiresAt).IsRequired();

        builder.HasIndex(s => s.TokenHash).IsUnique();
        builder.HasIndex(s => s.SessionId);

        builder
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
