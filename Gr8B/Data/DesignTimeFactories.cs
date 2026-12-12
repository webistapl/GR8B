using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Gr8B.Models;

namespace Gr8B.Data;

// Design-time creation never builds the HTTP host, logs into a business DB, or bootstraps accounts.
public sealed class AppDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(DesignTimeConnection.Get("DefaultConnection"), pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "erp"))
        .Options);
}

public sealed class AuthDesignTimeFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AuthDbContext>()
        .UseNpgsql(DesignTimeConnection.Get("AuthConnection"), pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "auth"))
        .Options);
}

internal static class DesignTimeConnection
{
    public static string Get(string name) => Environment.GetEnvironmentVariable("ConnectionStrings__" + name)
        ?? throw new InvalidOperationException("Set ConnectionStrings__" + name + " to an isolated PostgreSQL database before using EF tools.");
}
