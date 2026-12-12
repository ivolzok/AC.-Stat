using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Backend.Infrastructure.Data;

internal sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuration = WebApplication.CreateBuilder(args).Configuration;
        var options = new DbContextOptionsBuilder<AppDbContext>();

        if (string.IsNullOrWhiteSpace(configuration["Database:Username"]) &&
            string.IsNullOrWhiteSpace(configuration["Database:Password"]))
        {
            options.UseNpgsql();
        }
        else
        {
            options.UseNpgsql(DatabaseConnectionString.Build(configuration));
        }

        return new AppDbContext(options.Options);
    }
}
