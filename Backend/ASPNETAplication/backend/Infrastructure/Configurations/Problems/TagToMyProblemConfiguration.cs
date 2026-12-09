using Backend.Domain.Entities.Problems;
using Backend.Domain.Entities.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Problems;

internal class TagToMyProblemConfiguration : IEntityTypeConfiguration<TagToMyProblem>
{
    public void Configure(EntityTypeBuilder<TagToMyProblem> builder)
    {
        builder.ToTable("TagToMyProblems");

        builder.HasKey(x => new { x.MyProblemId, x.TagId });

        builder.Property(x => x.MyProblemId)
            .IsRequired();

        builder.Property(x => x.TagId)
            .IsRequired();

        builder.HasIndex(x => x.TagId);

        builder.HasOne(x => x.MyProblem)
            .WithMany()
            .HasForeignKey(x => x.MyProblemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
