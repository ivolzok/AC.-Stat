using Backend.Domain.Entities.Pools;
using Backend.Domain.Entities.Problems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Pools;

internal class MyProblemToPoolConfiguration : IEntityTypeConfiguration<MyProblemToPool>
{
    public void Configure(EntityTypeBuilder<MyProblemToPool> builder)
    {
        builder.ToTable("MyProblemToPools", table =>
        {
            table.HasCheckConstraint(
                "CK_MyProblemToPools_Position",
                "\"Position\" >= 0");
        });

        builder.HasKey(x => new { x.PoolId, x.MyProblemId });

        builder.Property(x => x.PoolId)
            .IsRequired();

        builder.Property(x => x.MyProblemId)
            .IsRequired();

        builder.Property(x => x.Position)
            .IsRequired();

        builder.HasIndex(x => new { x.PoolId, x.Position });

        builder.HasIndex(x => x.MyProblemId);

        builder.HasOne(x => x.Pool)
            .WithMany()
            .HasForeignKey(x => x.PoolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<MyProblem>()
            .WithMany()
            .HasForeignKey(x => x.MyProblemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
