using Backend.Domain.Entities.Groups;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Data;

internal class AppDbContext :  DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
    
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
            
    }
}