using Backend.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Users;

internal class PendingRegistrationConfiguration : IEntityTypeConfiguration<PendingRegistration>
{
    public void Configure(EntityTypeBuilder<PendingRegistration> builder)
    {
        builder.ToTable("PendingRegistrations");

        builder.HasKey(x => x.Email);

        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.Property(x => x.Email)
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.PasswordHash)
            .IsRequired();

        builder.Property(x => x.ConfirmationCodeHash)
            .IsRequired(false);

        builder.Property(x => x.CodeExpiresAt)
            .IsRequired(false)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.LastCodeSentAt)
            .IsRequired(false)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ExpiresAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");
    }
}