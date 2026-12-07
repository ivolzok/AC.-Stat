using Backend.Domain.Entities.Problems;
using Backend.Domain.Entities.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Problems;

internal class TagToProblemConfiguration : IEntityTypeConfiguration<TagToProblem>
{
    public void Configure(EntityTypeBuilder<TagToProblem> builder)
    {
        builder.ToTable("TagToProblems");

        builder.HasKey(x => new { x.ProblemId, x.TagId });

        builder.Property(x => x.ProblemId)
            .IsRequired();

        builder.Property(x => x.TagId)
            .IsRequired();

        builder.HasIndex(x => x.TagId);

        builder.HasOne(x => x.Problem)
            .WithMany()
            .HasForeignKey(x => x.ProblemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
