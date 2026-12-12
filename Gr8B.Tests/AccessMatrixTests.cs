using System.Net;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-002: macierz anonimowy / użytkownik biznesowy / administrator na faktycznych trasach.</summary>
public class AccessMatrixTests
{
    private const string Pwd = "Test!2345abc";
    private const string Admin = AuthorizationPolicies.AdminRole;

    private static async Task<AppFactory> NewFactoryAsync()
    {
        var f = new AppFactory();
        await f.InitializeAuthAsync();
        return f;
    }

    private static bool IsAuthRedirect(HttpResponseMessage r) =>
        r.StatusCode == HttpStatusCode.Redirect
        && r.Headers.Location != null
        && (r.Headers.Location.ToString().Contains("/Account/Login") || r.Headers.Location.ToString().Contains("/Account/AccessDenied"));

    private static async Task<HttpClient> LoggedInAsync(AppFactory f, string user, params string[] roles)
    {
        await f.SeedUserAsync(user, Pwd, roles);
        var c = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(c, user, Pwd)).StatusCode);
        return c;
    }

    // --- Metadane wszystkich akcji (faktyczny routing) ---

    private static List<ControllerActionDescriptor> Actions(AppFactory f) =>
        f.Services.GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items.OfType<ControllerActionDescriptor>().ToList();

    private static string Name(ControllerActionDescriptor d) => $"{d.ControllerName}.{d.ActionName}";

    [Fact]
    public async Task Only_explicit_public_actions_allow_anonymous()
    {
        using var f = await NewFactoryAsync();
        var anonymous = Actions(f)
            .Where(d => d.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            .Select(Name).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(new[] { "Account.AccessDenied", "Account.Login", "Error.Index", "Home.Error" }, anonymous);
    }

    [Fact]
    public async Task No_action_opts_out_of_antiforgery()
    {
        using var f = await NewFactoryAsync();
        Assert.Empty(AntiforgeryAudit.OptOuts(AntiforgeryAudit.Actions(f.Services)));
    }

    [Fact]
    public async Task Antiforgery_audit_detects_mvc_ignore_antiforgery_on_action_and_controller()
    {
        // Kontrolowana próba regresji: host z kontrolerami próbnymi mającymi [IgnoreAntiforgeryToken].
        using var f = new AppFactory(withProbe: true);
        await f.InitializeAuthAsync();

        Assert.Equal(new[] { "ProbeAction.Post", "ProbeControllerLevel.Post" },
            AntiforgeryAudit.OptOuts(AntiforgeryAudit.Actions(f.Services)));

        // Obejście jest realne: POST bez tokenu przechodzi, więc audyt chroni przed rzeczywistym ryzykiem.
        var c = NewClient(f);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsync("/probe/action", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsync("/probe/controller", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
        // Akcje aplikacji w tym hoście nadal są chronione.
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
    }
    [Fact]
    public async Task Account_and_role_administration_actions_require_administration_policies()
    {
        using var f = await NewFactoryAsync();
        var all = Actions(f);

        foreach (var d in all.Where(d => d.ControllerName is "User" or "Roles"))
            Assert.Contains(d.EndpointMetadata.OfType<IAuthorizeData>(), a => a.Policy == AuthorizationPolicies.UserAdministration);

        foreach (var d in all.Where(d => d.ControllerName == "Logs"))
            Assert.Contains(d.EndpointMetadata.OfType<IAuthorizeData>(), a => a.Policy == AuthorizationPolicies.SystemAdministration);
    }

    // --- Anonimowy ---

    public static IEnumerable<object[]> GetRoutes() => new[]
    {
        "/", "/Home", "/Home/Index", "/Home/Privacy", "/Home/GetEarningsData",
        "/Message", "/Message/UnreadedMessages", "/SalesOrderLine",
        "/SalesOrders", "/InventTables", "/CustTables", "/VendTables", "/ProjTables",
        "/PurchOrders", "/SalesInvoiceTables", "/SalesQuotationTables",
        "/CrmActivityTables", "/CrmContactPersons",
        "/User", "/User/Create", "/Admin/Roles", "/Admin/Roles/Create", "/Logs"
    }.Select(u => new object[] { u });

    [Theory]
    [MemberData(nameof(GetRoutes))]
    public async Task Anonymous_get_is_redirected_to_login(string url)
    {
        using var f = await NewFactoryAsync();
        var r = await NewClient(f).GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("/Account/Login", r.Headers.Location!.ToString());
        Assert.Equal(0, f.Menu.Calls);
    }

    [Theory]
    [InlineData("/User/Create")]
    [InlineData("/User/AssignRole")]
    [InlineData("/User/ResetPassword")]
    [InlineData("/User/DeleteUser")]
    [InlineData("/User/ToggleLockout")]
    [InlineData("/User/AjaxCreate")]
    [InlineData("/Admin/Roles/Create")]
    public async Task Anonymous_post_to_administration_changes_nothing(string url)
    {
        using var f = await NewFactoryAsync();
        var target = await f.SeedUserAsync("victim", Pwd, "Sprzedaż");
        var c = NewClient(f);

        var r = await c.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = target, ["role"] = Admin, ["newPassword"] = "Hacked!12345",
            ["Email"] = "evil@example.test", ["Password"] = "Hacked!12345", ["Name"] = "Evil"
        }));

        Assert.True(IsAuthRedirect(r), $"Oczekiwano przekierowania do logowania, jest {(int)r.StatusCode}.");

        using var s = f.Services.CreateScope();
        var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var victim = (await um.FindByIdAsync(target))!;
        Assert.Equal(new[] { "Sprzedaż" }, (await um.GetRolesAsync(victim)).ToArray());
        Assert.True(await um.CheckPasswordAsync(victim, Pwd));
        Assert.Single(um.Users.ToList());
        Assert.Null(await um.FindByEmailAsync("evil@example.test"));
    }

    [Fact]
    public async Task Public_error_endpoints_are_anonymous_and_do_not_load_the_menu()
    {
        using var f = await NewFactoryAsync();
        var c = NewClient(f);

        var home = await c.GetAsync("/Home/Error");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);

        var coded = await c.GetAsync("/Error/404");
        Assert.Equal(HttpStatusCode.NotFound, coded.StatusCode);

        Assert.Equal(0, f.Menu.Calls);
    }

    // --- Użytkownik biznesowy ---

    [Theory]
    [InlineData("/Home/Privacy", HttpStatusCode.OK)]
    [InlineData("/Message/UnreadedMessages", HttpStatusCode.OK)]
    public async Task Logged_in_user_without_extra_role_can_open_general_pages(string url, HttpStatusCode expected)
    {
        using var f = await NewFactoryAsync();
        var c = await LoggedInAsync(f, "bob", "Magazyn");
        Assert.Equal(expected, (await c.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("/Home")]
    [InlineData("/Message")]
    [InlineData("/SalesOrderLine")]
    public async Task Logged_in_user_is_not_denied_general_pages_with_known_defects(string url)
    {
        using var f = await NewFactoryAsync();
        var c = await LoggedInAsync(f, "bob", "Magazyn");
        // Sprawdzamy wyłącznie decyzję autoryzacji. Pulpit Home czyta bazę biznesową (nie tworzoną w hoście testowym),
        // widok Message/Index oczekuje modelu, a widok SalesOrderLine/Index nie istnieje: to wady poza zakresem TSK-002.
        Assert.False(IsAuthRedirect(await c.GetAsync(url)));
    }

    [Theory]
    [InlineData("/SalesOrders")]
    [InlineData("/InventTables")]
    public async Task Sales_pages_are_denied_without_sales_or_admin_role(string url)
    {
        using var f = await NewFactoryAsync();
        var c = await LoggedInAsync(f, "bob", "Magazyn");
        var r = await c.GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("/Account/AccessDenied", r.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("Sprzedaż")]
    [InlineData(Admin)]
    public async Task Sales_pages_are_not_denied_for_sales_and_admin(string role)
    {
        using var f = await NewFactoryAsync();
        var c = await LoggedInAsync(f, "u1", role);
        // Strony czytają bazę biznesową, której host testowy nie tworzy: sprawdzamy wyłącznie decyzję autoryzacji.
        Assert.False(IsAuthRedirect(await c.GetAsync("/SalesOrders")));
        Assert.False(IsAuthRedirect(await c.GetAsync("/InventTables")));
    }

    [Fact]
    public async Task Business_user_with_valid_token_still_cannot_change_accounts()
    {
        using var f = await NewFactoryAsync();
        var target = await f.SeedUserAsync("victim", Pwd, "Sprzedaż");
        var c = await LoggedInAsync(f, "bob", "Sprzedaż");
        var token = MetaToken(await c.GetStringAsync("/Home/Privacy"));

        foreach (var (url, extra) in new[]
        {
            ("/User/DeleteUser", new Dictionary<string, string>()),
            ("/User/ToggleLockout", new Dictionary<string, string>()),
            ("/User/AssignRole", new Dictionary<string, string> { ["role"] = Admin }),
            ("/User/ResetPassword", new Dictionary<string, string> { ["newPassword"] = "Hacked!12345" })
        })
        {
            var form = new Dictionary<string, string>(extra) { ["userId"] = target, ["__RequestVerificationToken"] = token };
            var r = await c.PostAsync(url, new FormUrlEncodedContent(form));
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
            Assert.Contains("/Account/AccessDenied", r.Headers.Location!.ToString());
        }

        using var s = f.Services.CreateScope();
        var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var victim = (await um.FindByIdAsync(target))!;
        Assert.Equal(new[] { "Sprzedaż" }, (await um.GetRolesAsync(victim)).ToArray());
        Assert.True(await um.CheckPasswordAsync(victim, Pwd));
        Assert.False(victim.LockoutEnd.HasValue);
    }

    // --- Administrator i CSRF ---

    [Theory]
    [InlineData("/User/Create")]
    [InlineData("/User/AssignRole")]
    [InlineData("/User/ResetPassword")]
    [InlineData("/User/DeleteUser")]
    [InlineData("/User/ToggleLockout")]
    [InlineData("/User/AjaxCreate")]
    [InlineData("/Admin/Roles/Create")]
    [InlineData("/Account/Logout")]
    public async Task Admin_post_without_token_is_rejected_and_changes_nothing(string url)
    {
        using var f = await NewFactoryAsync();
        var target = await f.SeedUserAsync("victim", Pwd, "Sprzedaż");
        var c = await LoggedInAsync(f, "alice", Admin);

        var r = await c.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = target, ["role"] = Admin, ["newPassword"] = "Hacked!12345", ["Name"] = "X"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);

        using var s = f.Services.CreateScope();
        var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var victim = (await um.FindByIdAsync(target))!;
        Assert.Equal(new[] { "Sprzedaż" }, (await um.GetRolesAsync(victim)).ToArray());
        Assert.True(await um.CheckPasswordAsync(victim, Pwd));
        // Wylogowanie bez tokenu również nie kończy sesji.
        Assert.False(IsAuthRedirect(await c.GetAsync("/Home")));
    }

    [Fact]
    public async Task Admin_with_token_can_reset_password_and_toggle_lockout_of_another_account()
    {
        using var f = await NewFactoryAsync();
        var target = await f.SeedUserAsync("victim", Pwd, "Sprzedaż");
        var c = await LoggedInAsync(f, "alice", Admin);
        var token = MetaToken(await c.GetStringAsync("/User"));

        var reset = await c.PostAsync("/User/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = target, ["newPassword"] = "Fresh!98765xy", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, reset.StatusCode);

        var lockout = await c.PostAsync("/User/ToggleLockout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = target, ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, lockout.StatusCode);

        using var s = f.Services.CreateScope();
        var um = s.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var victim = (await um.FindByIdAsync(target))!;
        Assert.True(await um.CheckPasswordAsync(victim, "Fresh!98765xy"));
        Assert.True(await um.IsLockedOutAsync(victim));
    }

    // --- Logowanie / wylogowanie ---

    [Fact]
    public async Task Login_ignores_external_return_url()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, Admin);
        var c = NewClient(f);
        var token = FormToken(await c.GetStringAsync("/Account/Login"));
        var r = await c.PostAsync("/Account/Login?returnUrl=" + Uri.EscapeDataString("https://evil.example/"),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Username"] = "alice", ["Password"] = Pwd, ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.False(r.Headers.Location!.IsAbsoluteUri);
    }

    [Fact]
    public async Task Login_returns_to_requested_local_page_and_logout_returns_to_login()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, Admin);
        var c = NewClient(f);

        var denied = await c.GetAsync("/User");
        Assert.Contains("/Account/Login", denied.Headers.Location!.ToString());

        var token = FormToken(await c.GetStringAsync("/Account/Login"));
        var login = await c.PostAsync("/Account/Login?returnUrl=%2FUser", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "alice", ["Password"] = Pwd, ["__RequestVerificationToken"] = token
        }));
        Assert.Equal("/User", login.Headers.Location!.ToString());

        var page = await c.GetStringAsync("/User");
        var logout = await c.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = FormToken(page)
        }));
        Assert.Contains("/Account/Login", logout.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Bootstrap_command_rejects_password_passed_as_argument()
    {
        // Przekazanie hasła w argumentach kończy proces przed zbudowaniem hosta (bez dostępu do bazy).
        var entry = typeof(Program).Assembly.EntryPoint!;
        var code = await Task.Run(() => entry.Invoke(null, new object[] { new[] { "--bootstrap-admin", "--Bootstrap:AdminPassword=x" } }));
        var exit = code is Task<int> t ? await t : (int)code!;
        Assert.Equal(2, exit);
    }
}