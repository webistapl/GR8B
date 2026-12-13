using Gr8B.Data;
using Gr8B.Models;
using Gr8B.Models.Identity;
using Gr8B.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gr8B.Tests;

/// <summary>Aplikacja z izolowaną bazą Identity (SQLite in-memory). Nie dotyka bazy użytkownika.</summary>
public sealed class AppFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _authConnection = new("DataSource=:memory:");
    private readonly SqliteConnection _appConnection = new("DataSource=:memory:");

    public CountingMenuService Menu { get; } = new();

    private readonly bool _withProbe;
    private readonly Action<IServiceCollection>? _configure;

    public AppFactory(bool withProbe = false, Action<IServiceCollection>? configure = null)
    {
        _withProbe = withProbe;
        _configure = configure;
        _authConnection.Open();
        _appConnection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Konfiguracja bez sekretów; sink Serilog do SQL Server nie jest używany w testach.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Serilog:WriteTo:0:Name"] = "Console",
                ["Serilog:WriteTo:0:Args:connectionString"] = null,
                ["Serilog:WriteTo:0:Args:tableName"] = null,
                ["Serilog:WriteTo:0:Args:autoCreateSqlTable"] = null,
                ["Serilog:WriteTo:0:Args:restrictedToMinimumLevel"] = null
            });
        });

        builder.ConfigureServices(services =>
        {
            ReplaceWithSqlite<AuthDbContext>(services, _authConnection);
            ReplaceWithSqlite<AppDbContext>(services, _appConnection);

            if (_withProbe)
                services.AddControllersWithViews().AddApplicationPart(typeof(AppFactory).Assembly);

            services.RemoveAll<IMenuService>();
            services.AddSingleton<IMenuService>(Menu);
            _configure?.Invoke(services);
        });
    }

    private static void ReplaceWithSqlite<TContext>(IServiceCollection services, SqliteConnection connection)
        where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        // EF 9: konfiguracja opcji jest rejestrowana jako IDbContextOptionsConfiguration<TContext> (typ wewn�trzny).
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseSqlite(connection));
    }

    public async Task InitializeAuthAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.EnsureCreatedAsync();
    }

    /// <summary>
    /// Tworzy na SQLite tylko tabele spółek z tych samych konfiguracji EF co produkcyjny AppDbContext
    /// (pełny model ERP wymaga sekwencji PostgreSQL i nie powstaje na SQLite).
    /// </summary>
    public async Task InitializeCompaniesAsync()
    {
        var options = new DbContextOptionsBuilder<CompanyTablesContext>().UseSqlite(_appConnection).Options;
        await using var tables = new CompanyTablesContext(options);
        await tables.Database.EnsureCreatedAsync();
    }

    public async Task<long> SeedCompanyAsync(string dataAreaId, string name, bool active = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var company = new Company { DataAreaId = dataAreaId, CompanyName = name, IsActive = active, CreatedDateTime = DateTime.UtcNow };
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        return company.RecId;
    }

    public async Task SetMembershipAsync(string userId, long companyRecId, bool member)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var m = await db.CompanyMemberships.SingleOrDefaultAsync(x => x.UserId == userId && x.CompanyRecId == companyRecId);
        if (m == null && member)
            db.CompanyMemberships.Add(new CompanyMembership { UserId = userId, CompanyRecId = companyRecId, CreatedDateTime = DateTime.UtcNow });
        else if (m != null)
            m.RevokedDateTime = member ? null : DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task<string> SeedUserAsync(string userName, string password, params string[] roles)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in roles)
            if (!await roleManager.RoleExistsAsync(role))
                Assert.True((await roleManager.CreateAsync(new IdentityRole(role))).Succeeded);

        var user = new ApplicationUser { UserName = userName, Email = $"{userName}@example.test", EmailConfirmed = true };
        var created = await users.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join(";", created.Errors.Select(e => e.Code)));
        if (roles.Length > 0)
            Assert.True((await users.AddToRolesAsync(user, roles)).Succeeded);
        return user.Id;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _authConnection.Dispose();
            _appConnection.Dispose();
        }
    }
}

/// <summary>Zlicza wywołania menu: strony publiczne nie mogą ich wywoływać.</summary>
public sealed class CountingMenuService : IMenuService
{
    public int Calls;

    public Task<List<MenuItem>> GetMenuForUserAsync(string[] userRoles)
    {
        Interlocked.Increment(ref Calls);
        return Task.FromResult(new List<MenuItem>());
    }
}

