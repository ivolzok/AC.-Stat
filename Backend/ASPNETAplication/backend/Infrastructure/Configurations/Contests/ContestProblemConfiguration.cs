using Backend.Domain.Entities.Contests;
using Backend.Domain.Entities.Problems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Contests;

internal class ContestProblemConfiguration : IEntityTypeConfiguration<ContestProblem>
{
    public void Configure(EntityTypeBuilder<ContestProblem> builder)
    {
        builder.ToTable("ContestProblems", table =>
        {
            table.HasCheckConstraint(
                "CK_ContestProblems_Rate",
                "\"Rate\" >= 0 AND \"Rate\" <= 1000");

            table.HasCheckConstraint(
                "CK_ContestProblems_Points",
                "\"Points\" >= 1 AND \"Points\" <= 100");

            table.HasCheckConstraint(
                "CK_ContestProblems_Position",
                "\"Position\" >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ContestId)
            .IsRequired();

        builder.Property(x => x.ProblemId)
            .IsRequired();

        builder.Property(x => x.Position)
            .IsRequired();

        builder.Property(x => x.Rate)
            .IsRequired();

        builder.Property(x => x.Points)
            .IsRequired();

        builder.Property(x => x.Tags)
            .HasField("_tags")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired()
            .HasColumnType("text[]");

        builder.HasIndex(x => new { x.ContestId, x.ProblemId })
            .IsUnique();

        builder.HasIndex(x => new { x.ContestId, x.Position })
            .IsUnique();

        builder.HasIndex(x => x.ProblemId);

        builder.HasOne(x => x.Contest)
            .WithMany()
            .HasForeignKey(x => x.ContestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Problem>()
            .WithMany()
            .HasForeignKey(x => x.ProblemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
