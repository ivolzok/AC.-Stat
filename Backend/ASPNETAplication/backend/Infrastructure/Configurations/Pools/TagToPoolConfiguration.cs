using Backend.Domain.Entities.Pools;
using Backend.Domain.Entities.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Pools;

internal class TagToPoolConfiguration : IEntityTypeConfiguration<TagToPool>
{
    public void Configure(EntityTypeBuilder<TagToPool> builder)
    {
        builder.ToTable("TagToPools");

        builder.HasKey(x => new { x.PoolId, x.TagId });

        builder.Property(x => x.PoolId)
            .IsRequired();

        builder.Property(x => x.TagId)
            .IsRequired();

        builder.HasIndex(x => x.TagId);

        builder.HasOne(x => x.Pool)
            .WithMany()
            .HasForeignKey(x => x.PoolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
