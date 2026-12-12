using Backend.Domain.Entities.Users;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Entities.Problems;
using Backend.Domain.Entities.Tags;
using Backend.Domain.Entities.Pools;
using Backend.Domain.Entities.Contests;
using Backend.Domain.Entities.Solutions;
using Backend.Infrastructure.Configurations.Users;
using Backend.Infrastructure.Configurations.Groups;
using Backend.Infrastructure.Configurations.Problems;
using Backend.Infrastructure.Configurations.Tags;
using Backend.Infrastructure.Configurations.Pools;
using Backend.Infrastructure.Configurations.Contests;
using Backend.Infrastructure.Configurations.Solutions;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Data;

internal class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<UserLink> UserLinks { get; set; } = null!;
    public DbSet<PendingRegistration> PendingRegistrations { get; set; } = null!;

    public DbSet<Group> Groups { get; set; } = null!;
    public DbSet<UserToGroup> UserToGroups { get; set; } = null!;
    public DbSet<Invitation> Invitations { get; set; } = null!;

    public DbSet<Problem> Problems { get; set; } = null!;
    public DbSet<MyProblem> MyProblems { get; set; } = null!;
    public DbSet<TagToProblem> TagToProblems { get; set; } = null!;
    public DbSet<TagToMyProblem> TagToMyProblems { get; set; } = null!;

    public DbSet<Tag> Tags { get; set; } = null!;

    public DbSet<Pool> Pools { get; set; } = null!;
    public DbSet<MyProblemToPool> MyProblemToPools { get; set; } = null!;
    public DbSet<TagToPool> TagToPools { get; set; } = null!;

    public DbSet<Contest> Contests { get; set; } = null!;
    public DbSet<ContestProblem> ContestProblems { get; set; } = null!;

    public DbSet<Solution> Solutions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new UserLinkConfiguration());
        modelBuilder.ApplyConfiguration(new PendingRegistrationConfiguration());

        modelBuilder.ApplyConfiguration(new GroupConfiguration());
        modelBuilder.ApplyConfiguration(new UserToGroupConfiguration());
        modelBuilder.ApplyConfiguration(new InvitationConfiguration());

        modelBuilder.ApplyConfiguration(new ProblemConfiguration());
        modelBuilder.ApplyConfiguration(new MyProblemConfiguration());
        modelBuilder.ApplyConfiguration(new TagToProblemConfiguration());
        modelBuilder.ApplyConfiguration(new TagToMyProblemConfiguration());

        modelBuilder.ApplyConfiguration(new TagConfiguration());

        modelBuilder.ApplyConfiguration(new PoolConfiguration());
        modelBuilder.ApplyConfiguration(new MyProblemToPoolConfiguration());
        modelBuilder.ApplyConfiguration(new TagToPoolConfiguration());

        modelBuilder.ApplyConfiguration(new ContestConfiguration());
        modelBuilder.ApplyConfiguration(new ContestProblemConfiguration());

        modelBuilder.ApplyConfiguration(new SolutionConfiguration());
    }
}
