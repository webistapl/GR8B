using System.Net;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Microsoft.AspNetCore.Identity;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>Regresje po review Codexa: R1 (role Admin) i R2 (publiczne /Error/{code}).</summary>
public class RoleAndErrorTests
{
    private const string Pwd = "Test!2345abc";
    private const string Admin = AuthorizationPolicies.AdminRole;

    private static async Task<AppFactory> NewFactoryAsync()
    {
        var f = new AppFactory();
        await f.InitializeAuthAsync();
        return f;
    }

    private static async Task<(HttpClient client, string token, string adminRoleId, string otherRoleId)> SetupAsync(AppFactory f)
    {
        await f.SeedUserAsync("alice", Pwd, Admin, "Magazyn");
        var c = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(c, "alice", Pwd)).StatusCode);
        var token = MetaToken(await c.GetStringAsync("/User"));
        using var s = f.Services.CreateScope();
        var rm = s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        return (c, token, (await rm.FindByNameAsync(Admin))!.Id, (await rm.FindByNameAsync("Magazyn"))!.Id);
    }

    private static Task<HttpResponseMessage> Post(HttpClient c, string url, string token, params (string k, string v)[] f)
    {
        var form = f.ToDictionary(x => x.k, x => x.v);
        form["__RequestVerificationToken"] = token;
        return c.PostAsync(url, new FormUrlEncodedContent(form));
    }

    private static async Task AssertAdminAccessIntactAsync(AppFactory f, HttpClient c)
    {
        using var s = f.Services.CreateScope();
        var rm = s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.NotNull(await rm.FindByNameAsync(Admin));
        Assert.Single(await um.GetUsersInRoleAsync(Admin));
        // Konto nadal wchodzi do administracji (nowe logowanie, nowa sesja).
        var fresh = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(fresh, "alice", Pwd)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await fresh.GetAsync("/User")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/User")).StatusCode);
    }

    [Theory]
    [InlineData("Superadmin")]
    [InlineData("admin")]
    public async Task Admin_role_cannot_be_renamed(string newName)
    {
        using var f = await NewFactoryAsync();
        var (c, token, adminId, _) = await SetupAsync(f);

        var r = await Post(c, $"/Admin/Roles/Edit/{adminId}", token, ("Id", adminId), ("Name", newName));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode); // formularz z błędem, bez zapisu
        Assert.Contains("Nie można zmienić nazwy roli Admin.", WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));

        using (var s = f.Services.CreateScope())
            Assert.Equal(Admin, (await s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().FindByIdAsync(adminId))!.Name);
        await AssertAdminAccessIntactAsync(f, c);
    }

    [Fact]
    public async Task Admin_role_cannot_be_deleted()
    {
        using var f = await NewFactoryAsync();
        var (c, token, adminId, _) = await SetupAsync(f);

        var r = await Post(c, $"/Admin/Roles/Delete/{adminId}", token);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var index = WebUtility.HtmlDecode(await (await c.GetAsync("/Admin/Roles")).Content.ReadAsStringAsync());
        Assert.Contains("Nie można usunąć roli Admin.", index);

        await AssertAdminAccessIntactAsync(f, c);
    }

    [Fact]
    public async Task Other_roles_can_still_be_renamed_and_deleted()
    {
        using var f = await NewFactoryAsync();
        var (c, token, _, otherId) = await SetupAsync(f);

        var rename = await Post(c, $"/Admin/Roles/Edit/{otherId}", token, ("Id", otherId), ("Name", "Logistyka"));
        Assert.Equal(HttpStatusCode.Redirect, rename.StatusCode);
        using (var s = f.Services.CreateScope())
            Assert.Equal("Logistyka", (await s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().FindByIdAsync(otherId))!.Name);

        var del = await Post(c, $"/Admin/Roles/Delete/{otherId}", token);
        Assert.Equal(HttpStatusCode.Redirect, del.StatusCode);
        using (var s = f.Services.CreateScope())
            Assert.Null(await s.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().FindByIdAsync(otherId));

        await AssertAdminAccessIntactAsync(f, c);
    }

    [Theory]
    [InlineData("/Error/404", HttpStatusCode.NotFound, "Nie znaleziono strony.")]
    [InlineData("/Error/403", HttpStatusCode.Forbidden, "Brak uprawnień do tej strony.")]
    [InlineData("/Error/500", HttpStatusCode.InternalServerError, "Wystąpił błąd serwera.")]
    [InlineData("/Error/200", HttpStatusCode.NotFound, "Nie znaleziono strony.")]
    public async Task Anonymous_error_page_returns_intended_code_without_menu(string url, HttpStatusCode code, string text)
    {
        using var f = await NewFactoryAsync();
        var r = await NewClient(f).GetAsync(url);
        Assert.Equal(code, r.StatusCode);
        var html = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
        Assert.Contains(text, html);
        Assert.DoesNotContain("accordion", html); // brak panelu menu głównego layoutu
        Assert.Equal(0, f.Menu.Calls);
    }

    [Fact]
    public async Task Home_error_still_works_anonymously()
    {
        using var f = await NewFactoryAsync();
        Assert.Equal(HttpStatusCode.OK, (await NewClient(f).GetAsync("/Home/Error")).StatusCode);
    }
}