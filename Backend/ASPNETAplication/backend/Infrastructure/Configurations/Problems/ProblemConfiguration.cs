using Backend.Domain.Entities.Problems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Problems;

internal class ProblemConfiguration : IEntityTypeConfiguration<Problem>
{
    public void Configure(EntityTypeBuilder<Problem> builder)
    {
        builder.ToTable("Problems", table =>
        {
            table.HasCheckConstraint(
                "CK_Problems_Rate",
                "\"Rate\" >= 0 AND \"Rate\" <= 1000");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.PlatformProblemId)
            .IsRequired();

        builder.Property(x => x.Platform)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Problem.MaxNameLength);

        builder.Property(x => x.Link)
            .IsRequired()
            .HasMaxLength(Problem.MaxLinkLength);

        builder.Property(x => x.Statement)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(x => x.Rate)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new { x.Platform, x.PlatformProblemId })
            .IsUnique();
    }
}
