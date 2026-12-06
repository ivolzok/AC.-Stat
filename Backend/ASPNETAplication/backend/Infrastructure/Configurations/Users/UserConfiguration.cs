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
            .IsRequired(false)
            .HasMaxLength(150);

        builder.Property(x => x.Organization)
            .IsRequired(false)
            .HasMaxLength(150);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.LastActivityDate)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Email)
            .IsUnique();
    }
}