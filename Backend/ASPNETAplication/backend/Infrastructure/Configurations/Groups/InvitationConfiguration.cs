using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Groups;

internal class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.ToTable("Invitations", table =>
        {
            table.HasCheckConstraint(
                "CK_Invitations_MaxUses",
                "\"MaxUses\" > 0");

            table.HasCheckConstraint(
                "CK_Invitations_UsesCount",
                "\"UsesCount\" >= 0 AND \"UsesCount\" <= \"MaxUses\"");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.GroupId)
            .IsRequired();

        builder.Property(x => x.Token)
            .IsRequired();

        builder.Property(x => x.Role)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.MaxUses)
            .IsRequired();

        builder.Property(x => x.UsesCount)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Token)
            .IsUnique();

        builder.HasIndex(x => x.GroupId);

        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}