using Backend.Domain.Entities.Groups;
using Backend.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Groups;

internal class UserToGroupConfiguration : IEntityTypeConfiguration<UserToGroup>
{
    public void Configure(EntityTypeBuilder<UserToGroup> builder)
    {
        builder.ToTable("UserToGroups");

        builder.HasKey(x => new { x.UserId, x.GroupId });

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.GroupId)
            .IsRequired();

        builder.Property(x => x.Role)
            .IsRequired();

        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.GroupId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Group)
            .WithMany()
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}