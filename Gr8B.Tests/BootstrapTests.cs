using Gr8B.Data;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Gr8B.Tests;

public class BootstrapTests
{
    private const string Pwd = "Boot!2345abc";

    private static async Task<AppFactory> NewFactoryAsync()
    {
        var f = new AppFactory();
        await f.InitializeAuthAsync();
        return f;
    }

    private static AdminBootstrapper Make(IServiceScope s, BootstrapOptions o) => new(
        s.ServiceProvider.GetRequiredService<AuthDbContext>(),
        s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
        s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
        Options.Create(o));

    private static BootstrapOptions Valid(string password = Pwd) => new()
    {
        Enabled = true,
        AdminUserName = "root",
        AdminEmail = "root@example.test",
        AdminPassword = password
    };

    [Fact]
    public async Task Normal_startup_creates_no_roles_or_accounts()
    {
        using var f = await NewFactoryAsync();
        using var s = f.Services.CreateScope();
        Assert.Empty(s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().Roles);
        Assert.Empty(s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().Users);
    }

    [Fact]
    public async Task Creates_roles_and_admin_then_is_idempotent_without_password_reset()
    {
        using var f = await NewFactoryAsync();
        string hash;
        using (var s = f.Services.CreateScope())
        {
            var r = await Make(s, Valid()).RunAsync();
            Assert.Equal(BootstrapStatus.Created, r.Status);
            Assert.Equal(0, r.ExitCode);
            var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = (await um.FindByNameAsync("root"))!;
            Assert.True(await um.IsInRoleAsync(admin, AuthorizationPolicies.AdminRole));
            hash = admin.PasswordHash!;
            var roles = s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().Roles.Select(x => x.Name).ToList();
            Assert.Contains("Admin", roles);
            Assert.Contains("Sprzedaż", roles);
        }

        using (var s = f.Services.CreateScope())
        {
            var r = await Make(s, Valid("Other!9876xyz")).RunAsync();
            Assert.Equal(BootstrapStatus.AlreadyExists, r.Status);
            Assert.Equal(0, r.ExitCode);
            var admin = (await s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByNameAsync("root"))!;
            Assert.Equal(hash, admin.PasswordHash);
        }
    }

    [Fact]
    public async Task Name_collision_does_not_promote_existing_account()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("root", "Zzz!2345abc", "Sprzedaż");
        using var s = f.Services.CreateScope();
        var r = await Make(s, Valid()).RunAsync();
        Assert.Equal(BootstrapStatus.Conflict, r.Status);
        Assert.NotEqual(0, r.ExitCode);
        var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.False(await um.IsInRoleAsync((await um.FindByNameAsync("root"))!, AuthorizationPolicies.AdminRole));
    }

    [Fact]
    public async Task Rejected_password_rolls_back_everything()
    {
        using var f = await NewFactoryAsync();
        using var s = f.Services.CreateScope();
        var r = await Make(s, Valid("a")).RunAsync();
        Assert.Equal(BootstrapStatus.Failed, r.Status);
        Assert.NotEqual(0, r.ExitCode);
        Assert.DoesNotContain("a\"", r.Message);
        Assert.Empty(s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().Roles);
        Assert.Empty(s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().Users);
    }

    [Fact]
    public async Task Disabled_or_incomplete_configuration_fails_without_changes()
    {
        using var f = await NewFactoryAsync();
        using var s = f.Services.CreateScope();

        var disabled = Valid(); disabled.Enabled = false;
        var r1 = await Make(s, disabled).RunAsync();
        Assert.Equal(BootstrapStatus.Disabled, r1.Status);
        Assert.NotEqual(0, r1.ExitCode);

        var noPwd = Valid(); noPwd.AdminPassword = null;
        var r2 = await Make(s, noPwd).RunAsync();
        Assert.Equal(BootstrapStatus.InvalidConfiguration, r2.Status);
        Assert.NotEqual(0, r2.ExitCode);

        Assert.Empty(s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().Users);
    }
}