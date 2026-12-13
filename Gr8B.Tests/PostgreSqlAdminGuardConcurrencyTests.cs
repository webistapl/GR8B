using Gr8B.Data;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-063: dwie niezależne sesje (osobne połączenia, konteksty i transakcje Serializable) na rzeczywistym
/// PostgreSQL. Punkt synchronizacji w <see cref="AdminAccessGuard"/> wstrzymuje obie sesje po sprawdzeniu
/// warunków, a przed zapisem, więc operacje na pewno nakładają się w czasie (bez sleep i bez przypadku).
/// Baza jest tworzona z losową nazwą na instancji z GR8B_POSTGRES_TEST_A i usuwana po teście.
/// </summary>
public class PostgreSqlAdminGuardConcurrencyTests
{
    private const string Pwd = "Test!2345abc";
    private const string AdminRole = AuthorizationPolicies.AdminRole;

    [PostgreSqlTheory]
    [InlineData("delete", "delete", true)]
    [InlineData("delete", "lock", true)]
    [InlineData("lock", "delete", true)]
    [InlineData("lock", "lock", true)]
    [InlineData("delete", "delete", false)]
    [InlineData("delete", "lock", false)]
    [InlineData("lock", "delete", false)]
    [InlineData("lock", "lock", false)]
    [Trait("Category", "PostgreSQL")]
    public async Task Two_admins_revoking_each_other_never_leave_the_system_without_an_active_admin(
        string firstKind, string secondKind, bool actorsAreTheAdmins)
    {
        await using var db = await TemporaryDatabase.CreateAsync();
        var a = await db.SeedAsync("admin-a", admin: true);
        var b = await db.SeedAsync("admin-b", admin: true);
        var operator1 = actorsAreTheAdmins ? a : await db.SeedAsync("operator-1", admin: false);
        var operator2 = actorsAreTheAdmins ? b : await db.SeedAsync("operator-2", admin: false);
        var seeded = actorsAreTheAdmins ? 2 : 4;

        // Sesja 1 odbiera dostęp b, sesja 2 odbiera dostęp a. Dowolna ścieżka dobiera po jednej z każdej strony.
        var (first, second) = await db.RunOverlappingAsync(
            g => Revoke(g, firstKind, b, operator1),
            g => Revoke(g, secondKind, a, operator2));

        var succeeded = new[] { first, second }.Count(r => r.Succeeded);
        Assert.Equal(1, succeeded);
        var (winnerKind, loser, loserTarget) = first.Succeeded ? (firstKind, second, a) : (secondKind, first, b);
        Assert.Contains(loser.Status, new[] { AdminOperationStatus.LastAdminProtected, AdminOperationStatus.ConcurrencyConflict });
        Assert.False(string.IsNullOrWhiteSpace(loser.Error));

        // Pozostaje dokładnie ten administrator, którego dotyczyła odrzucona operacja, bez częściowych zmian.
        Assert.Equal(new[] { loserTarget }, (await db.ActiveAdminsAsync()).ToArray());
        Assert.Equal(winnerKind == "delete" ? seeded - 1 : seeded, await db.CountUsersAsync());
    }

    [PostgreSqlTheory]
    [InlineData("delete", "lock")]
    [InlineData("lock", "delete")]
    [Trait("Category", "PostgreSQL")]
    public async Task Independent_revocations_both_succeed_after_a_bounded_retry_when_an_admin_remains(
        string firstKind, string secondKind)
    {
        await using var db = await TemporaryDatabase.CreateAsync();
        var a = await db.SeedAsync("admin-a", admin: true);
        var b = await db.SeedAsync("admin-b", admin: true);
        var c = await db.SeedAsync("admin-c", admin: true);

        var (first, second) = await db.RunOverlappingAsync(
            g => Revoke(g, firstKind, b, a),
            g => Revoke(g, secondKind, c, a));

        // Pierwsza próba obu transakcji nakłada się; konflikt serializacji ponawia całą transakcję z nowym sprawdzeniem.
        Assert.True(first.Succeeded, first.Status + first.Error);
        Assert.True(second.Succeeded, second.Status + second.Error);
        Assert.Equal(new[] { a }, (await db.ActiveAdminsAsync()).ToArray());
    }

    private static Task<AdminOperationResult> Revoke(AdminAccessGuard guard, string kind, string target, string actor)
        => kind == "delete" ? guard.DeleteUserAsync(target, actor) : guard.ToggleLockoutAsync(target, actor);

    private sealed class Rendezvous
    {
        private int _arrived;
        private readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Kończy się dopiero, gdy druga sesja również dotarła do punktu; brak partnera = błąd testu.</summary>
        public Task ArriveAsync()
        {
            if (Interlocked.Increment(ref _arrived) == 2)
                _both.TrySetResult();
            return _both.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }
    }

    private sealed class SynchronizedGuard(AuthDbContext db, UserManager<ApplicationUser> users, Rendezvous rendezvous)
        : AdminAccessGuard(db, users)
    {
        protected override Task AfterChecksAsync(int attempt, CancellationToken ct)
            => attempt == 1 ? rendezvous.ArriveAsync() : Task.CompletedTask;
    }

    private sealed class Session : IDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;

        private Session(string connection)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddScoped(_ => PostgreSqlModelTests.Auth(connection));
            services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<AuthDbContext>();
            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
        }

        public static Session Open(string connection) => new(connection);
        public AuthDbContext Db => _scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        public UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        public RoleManager<IdentityRole> Roles => _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        public AdminAccessGuard Guard(Rendezvous rendezvous) => new SynchronizedGuard(Db, Users, rendezvous);

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }
    }

    private sealed class TemporaryDatabase : IAsyncDisposable
    {
        private readonly string _name;
        private readonly NpgsqlConnectionStringBuilder _server;
        private readonly string _connection;

        private TemporaryDatabase(NpgsqlConnectionStringBuilder server, string name)
        {
            _server = server;
            _name = name;
            _connection = new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = name }.ConnectionString;
        }

        public static async Task<TemporaryDatabase> CreateAsync()
        {
            var server = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GR8B_POSTGRES_TEST_A")!);
            Assert.Contains(server.Host, new[] { "localhost", "127.0.0.1" });
            Assert.StartsWith("gr8b_", server.Database!);
            var name = "gr8b_admin_" + Guid.NewGuid().ToString("N");
            await using (var admin = new NpgsqlConnection(server.ConnectionString))
            {
                await admin.OpenAsync();
                await new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin).ExecuteNonQueryAsync();
            }
            var db = new TemporaryDatabase(server, name);
            await using var auth = PostgreSqlModelTests.Auth(db._connection);
            await auth.Database.MigrateAsync();
            return db;
        }

        public async Task<string> SeedAsync(string userName, bool admin)
        {
            using var s = Session.Open(_connection);
            if (admin && !await s.Roles.RoleExistsAsync(AdminRole))
                Assert.True((await s.Roles.CreateAsync(new IdentityRole(AdminRole))).Succeeded);
            var user = new ApplicationUser { UserName = userName, Email = $"{userName}@example.test", EmailConfirmed = true };
            var created = await s.Users.CreateAsync(user, Pwd);
            Assert.True(created.Succeeded, string.Join(";", created.Errors.Select(e => e.Code)));
            if (admin)
                Assert.True((await s.Users.AddToRoleAsync(user, AdminRole)).Succeeded);
            return user.Id;
        }

        public async Task<(AdminOperationResult, AdminOperationResult)> RunOverlappingAsync(
            Func<AdminAccessGuard, Task<AdminOperationResult>> first,
            Func<AdminAccessGuard, Task<AdminOperationResult>> second)
        {
            var rendezvous = new Rendezvous();
            using var s1 = Session.Open(_connection);
            using var s2 = Session.Open(_connection);
            var t1 = Task.Run(() => first(s1.Guard(rendezvous)));
            var t2 = Task.Run(() => second(s2.Guard(rendezvous)));
            var results = await Task.WhenAll(t1, t2).WaitAsync(TimeSpan.FromSeconds(90));
            return (results[0], results[1]);
        }

        public async Task<string[]> ActiveAdminsAsync()
        {
            await using var auth = PostgreSqlModelTests.Auth(_connection);
            var admins = await (
                from u in auth.Users.AsNoTracking()
                join ur in auth.UserRoles on u.Id equals ur.UserId
                join r in auth.Roles on ur.RoleId equals r.Id
                where r.NormalizedName == AdminRole.ToUpperInvariant()
                select new { u.Id, u.LockoutEnabled, u.LockoutEnd }).ToListAsync();
            var now = DateTimeOffset.UtcNow;
            return admins.Where(x => !(x.LockoutEnabled && x.LockoutEnd.HasValue && x.LockoutEnd.Value > now))
                .Select(x => x.Id).ToArray();
        }

        public async Task<int> CountUsersAsync()
        {
            await using var auth = PostgreSqlModelTests.Auth(_connection);
            return await auth.Users.CountAsync();
        }

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();
            // Usuwamy wyłącznie bazę utworzoną przez ten test (losowa nazwa gr8b_admin_*).
            await using var admin = new NpgsqlConnection(_server.ConnectionString);
            await admin.OpenAsync();
            await new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)", admin).ExecuteNonQueryAsync();
        }
    }
}