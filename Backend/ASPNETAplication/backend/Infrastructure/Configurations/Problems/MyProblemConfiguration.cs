using Backend.Domain.Entities.Problems;
using Backend.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Configurations.Problems;

internal class MyProblemConfiguration : IEntityTypeConfiguration<MyProblem>
{
    public void Configure(EntityTypeBuilder<MyProblem> builder)
    {
        builder.ToTable("MyProblems", table =>
        {
            table.HasCheckConstraint(
                "CK_MyProblems_Rate",
                "\"Rate\" >= 0 AND \"Rate\" <= 1000");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.ProblemId)
            .IsRequired();

        builder.Property(x => x.Rate)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasIndex(x => new { x.UserId, x.ProblemId })
            .IsUnique();

        builder.HasIndex(x => x.ProblemId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Problem)
            .WithMany()
            .HasForeignKey(x => x.ProblemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}