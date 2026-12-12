using Backend.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Users;

internal class UserConfiguration
    : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Email)
            .IsRequired();

        builder.Property(x => x.PasswordHash)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(x => x.Organization)
            .HasMaxLength(150)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<int>()
            .IsConcurrencyToken();

        builder.Property(x => x.LastActivityDate)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Email)
            .IsUnique();
    }
}