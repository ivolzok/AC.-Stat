using Backend.Domain.Entities.Solutions;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Solutions;

internal class SolutionConfiguration : IEntityTypeConfiguration<Solution>
{
    public void Configure(EntityTypeBuilder<Solution> builder)
    {
        builder.ToTable("Solutions", table =>
        {
            table.HasCheckConstraint(
                "CK_Solutions_PlatformProblemId",
                "\"PlatformProblemId\" > 0");

            table.HasCheckConstraint(
                "CK_Solutions_Attempts",
                "\"Attempts\" >= 1");

            table.HasCheckConstraint(
                "CK_Solutions_Platform",
                $"\"Platform\" IN ({(int)PlatformType.Timus}, {(int)PlatformType.Acmp})");

            table.HasCheckConstraint(
                "CK_Solutions_Status_FirstSuccessDate",
                $"(\"Status\" = {(int)SolutionStatusType.Success} AND \"FirstSuccessDate\" IS NOT NULL) OR " +
                $"(\"Status\" = {(int)SolutionStatusType.Failure} AND \"FirstSuccessDate\" IS NULL)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Platform)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.PlatformProblemId)
            .IsRequired();

        builder.Property(x => x.Attempts)
            .IsRequired();

        builder.Property(x => x.FirstSuccessDate)
            .IsRequired(false)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.HasIndex(x => new { x.UserId, x.Platform, x.PlatformProblemId })
            .IsUnique();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
