using Backend.Domain.Entities.Contests;
using Backend.Domain.Entities.Groups;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Contests;

internal class ContestConfiguration : IEntityTypeConfiguration<Contest>
{
    public void Configure(EntityTypeBuilder<Contest> builder)
    {
        builder.ToTable("Contests", table =>
        {
            table.HasCheckConstraint(
                "CK_Contests_Dates",
                "\"EndsAt\" > \"StartsAt\"");
        });

        builder.HasKey(x => x.Id);

        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.GroupId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Contest.MaxNameLength);

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(Contest.MaxDescriptionLength);

        builder.Property(x => x.StartsAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.EndsAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new { x.GroupId, x.Name })
            .IsUnique();

        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}