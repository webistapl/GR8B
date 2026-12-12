using System.Net;
using Gr8B.Data;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Microsoft.AspNetCore.Identity;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

public class AdminGuardTests
{
    private const string Pwd = "Test!2345abc";
    private const string Admin = AuthorizationPolicies.AdminRole;

    private static async Task<AppFactory> NewFactoryAsync()
    {
        var f = new AppFactory();
        await f.InitializeAuthAsync();
        return f;
    }

    private static T Get<T>(IServiceScope s) where T : notnull => s.ServiceProvider.GetRequiredService<T>();

    [Fact]
    public async Task Own_account_cannot_be_deleted_or_locked()
    {
        using var f = await NewFactoryAsync();
        var a = await f.SeedUserAsync("a", Pwd, Admin);
        await f.SeedUserAsync("b", Pwd, Admin);
        using var s = f.Services.CreateScope();
        var guard = Get<AdminAccessGuard>(s);

        Assert.Equal(AdminOperationStatus.SelfProtected, (await guard.DeleteUserAsync(a, a)).Status);
        Assert.Equal(AdminOperationStatus.SelfProtected, (await guard.ToggleLockoutAsync(a, a)).Status);
    }

    [Fact]
    public async Task Last_active_admin_cannot_be_deleted_or_locked()
    {
        using var f = await NewFactoryAsync();
        var a = await f.SeedUserAsync("a", Pwd, Admin);
        var other = await f.SeedUserAsync("other", Pwd, "Sprzedaż");
        using var s = f.Services.CreateScope();
        var guard = Get<AdminAccessGuard>(s);

        Assert.Equal(AdminOperationStatus.LastAdminProtected, (await guard.DeleteUserAsync(a, other)).Status);
        Assert.Equal(AdminOperationStatus.LastAdminProtected, (await guard.ToggleLockoutAsync(a, other)).Status);
        Assert.NotNull(await Get<UserManager<ApplicationUser>>(s).FindByIdAsync(a));
    }

    [Fact]
    public async Task Locked_admin_does_not_count_as_active()
    {
        using var f = await NewFactoryAsync();
        var a = await f.SeedUserAsync("a", Pwd, Admin);
        var b = await f.SeedUserAsync("b", Pwd, Admin);
        var actor = await f.SeedUserAsync("actor", Pwd, "Sprzedaż");
        using var s = f.Services.CreateScope();
        var guard = Get<AdminAccessGuard>(s);

        Assert.True((await guard.ToggleLockoutAsync(b, actor)).Succeeded); // b zablokowany, a zostaje jedyny aktywny
        Assert.Equal(AdminOperationStatus.LastAdminProtected, (await guard.DeleteUserAsync(a, actor)).Status);
        Assert.True((await guard.ToggleLockoutAsync(b, actor)).Succeeded); // odblokowanie zawsze dozwolone
        Assert.True((await guard.DeleteUserAsync(a, actor)).Succeeded);
    }

    [Fact]
    public async Task Admin_can_be_deleted_when_another_active_admin_remains()
    {
        using var f = await NewFactoryAsync();
        var a = await f.SeedUserAsync("a", Pwd, Admin);
        var b = await f.SeedUserAsync("b", Pwd, Admin);
        using var s = f.Services.CreateScope();
        Assert.True((await Get<AdminAccessGuard>(s).DeleteUserAsync(a, b)).Succeeded);
    }

    [Fact]
    public async Task Missing_user_returns_not_found()
    {
        using var f = await NewFactoryAsync();
        using var s = f.Services.CreateScope();
        Assert.Equal(AdminOperationStatus.NotFound, (await Get<AdminAccessGuard>(s).DeleteUserAsync("nope", null)).Status);
    }

    [Fact]
    public async Task AssignRole_adds_role_idempotently_and_keeps_existing_roles()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, Admin);
        var target = await f.SeedUserAsync("bob", Pwd, "Sprzedaż", "Magazyn");

        var c = NewClient(f);
        await LoginAsync(c, "alice", Pwd);
        var token = MetaToken(await c.GetStringAsync("/User"));

        async Task<HttpResponseMessage> Assign(string role) => await c.PostAsync("/User/AssignRole",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["userId"] = target, ["role"] = role, ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, (await Assign(Admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Assign(Admin)).StatusCode); // idempotentnie
        Assert.Equal(HttpStatusCode.NotFound, (await Assign("NieMaTakiej")).StatusCode);

        using var s = f.Services.CreateScope();
        var um = Get<UserManager<ApplicationUser>>(s);
        var roles = await um.GetRolesAsync((await um.FindByIdAsync(target))!);
        Assert.Equal(new[] { Admin, "Magazyn", "Sprzedaż" }, roles.OrderBy(r => r, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task Delete_of_last_admin_through_http_is_refused()
    {
        using var f = await NewFactoryAsync();
        var a = await f.SeedUserAsync("alice", Pwd, Admin);
        var c = NewClient(f);
        await LoginAsync(c, "alice", Pwd);
        var token = MetaToken(await c.GetStringAsync("/User"));

        var r = await c.PostAsync("/User/DeleteUser", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = a, ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);

        using var s = f.Services.CreateScope();
        Assert.NotNull(await Get<UserManager<ApplicationUser>>(s).FindByIdAsync(a));
    }
}