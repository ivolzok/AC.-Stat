using Backend.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Users;

internal class UserLinkConfiguration : IEntityTypeConfiguration<UserLink>
{
    public void Configure(EntityTypeBuilder<UserLink> builder)
    {
        builder.ToTable("UserLinks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Platform)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.AccountLink)
            .IsRequired();

        builder.Property(x => x.LastSubmissionId)
            .IsRequired();

        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasIndex(x => new { x.UserId, x.Platform })
            .IsUnique();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}