using System.Net;
using System.Net.Http.Json;
using Gr8B.Security;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

public class AccessTests
{
    private const string Pwd = "Test!2345abc";

    private static async Task<AppFactory> NewFactoryAsync()
    {
        var f = new AppFactory();
        await f.InitializeAuthAsync();
        return f;
    }

    [Fact]
    public async Task Anonymous_request_to_business_page_redirects_to_login()
    {
        using var f = await NewFactoryAsync();
        var r = await NewClient(f).GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("/Account/Login", r.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/User")]
    [InlineData("/Admin/Roles")]
    [InlineData("/Logs")]
    public async Task Anonymous_request_to_admin_pages_redirects_to_login(string url)
    {
        using var f = await NewFactoryAsync();
        var r = await NewClient(f).GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("/Account/Login", r.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Public_pages_render_without_menu_or_business_data()
    {
        using var f = await NewFactoryAsync();
        var c = NewClient(f);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Account/Login")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Account/AccessDenied")).StatusCode);
        Assert.Equal(0, f.Menu.Calls);
    }

    [Fact]
    public async Task Login_password_field_is_masked()
    {
        using var f = await NewFactoryAsync();
        var html = await NewClient(f).GetStringAsync("/Account/Login");
        Assert.Contains("type=\"password\"", html);
    }

    [Theory]
    [InlineData("unknown", Pwd)]
    [InlineData("alice", "wrong-Password1!")]
    public async Task Failed_login_uses_one_message(string user, string password)
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, AuthorizationPolicies.AdminRole);
        var r = await LoginAsync(NewClient(f), user, password);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Nieprawidłowy login lub hasło.", WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Locked_account_gets_the_same_message_even_with_correct_password()
    {
        using var f = await NewFactoryAsync();
        var id = await f.SeedUserAsync("bob", Pwd, "Sprzedaż");
        using (var scope = f.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Gr8B.Models.Identity.ApplicationUser>>();
            var u = (await um.FindByIdAsync(id))!;
            await um.SetLockoutEnabledAsync(u, true);
            await um.SetLockoutEndDateAsync(u, DateTimeOffset.UtcNow.AddDays(1));
        }
        var r = await LoginAsync(NewClient(f), "bob", Pwd);
        var html = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
        Assert.Contains("Nieprawidłowy login lub hasło.", html);
        Assert.DoesNotContain("zablokowane", html);
    }

    [Fact]
    public async Task Business_user_is_denied_administration_but_may_log_in()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("bob", Pwd, "Sprzedaż");
        var c = NewClient(f);
        var login = await LoginAsync(c, "bob", Pwd);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        foreach (var url in new[] { "/User", "/Admin/Roles", "/Logs" })
        {
            var r = await c.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
            Assert.Contains("/Account/AccessDenied", r.Headers.Location!.ToString());
        }
    }

    [Fact]
    public async Task Post_without_token_is_rejected_and_with_header_token_is_accepted()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, AuthorizationPolicies.AdminRole);
        var c = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(c, "alice", Pwd)).StatusCode);

        var page = await c.GetStringAsync("/User");
        var token = MetaToken(page);

        var body = new { email = "new@example.test", password = Pwd, firstName = "N", role = AuthorizationPolicies.AdminRole };

        var noToken = await c.PostAsJsonAsync("/User/AjaxCreate", body);
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);

        var req = new HttpRequestMessage(HttpMethod.Post, "/User/AjaxCreate") { Content = JsonContent.Create(body) };
        req.Headers.Add("RequestVerificationToken", token);
        Assert.Equal(HttpStatusCode.OK, (await c.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task Admin_pages_expose_csrf_script_and_token()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, AuthorizationPolicies.AdminRole);
        var c = NewClient(f);
        await LoginAsync(c, "alice", Pwd);
        var html = await c.GetStringAsync("/User");
        Assert.NotEmpty(MetaToken(html));
        Assert.Contains("/js/csrf.js", html);
    }

    [Fact]
    public async Task Login_post_without_token_is_rejected()
    {
        using var f = await NewFactoryAsync();
        var r = await NewClient(f).PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "x",
            ["Password"] = "y"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Logout_is_post_only_with_token_and_ends_the_session()
    {
        using var f = await NewFactoryAsync();
        await f.SeedUserAsync("alice", Pwd, AuthorizationPolicies.AdminRole);
        var c = NewClient(f);
        await LoginAsync(c, "alice", Pwd);

        var page = await c.GetStringAsync("/User");
        var token = FormToken(page); // formularz Wyloguj w layoucie
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await c.GetAsync("/Account/Logout")).StatusCode);

        var r = await c.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await c.GetAsync("/User")).StatusCode);
        Assert.Contains("/Account/Login", (await c.GetAsync("/User")).Headers.Location!.ToString());
    }
}
