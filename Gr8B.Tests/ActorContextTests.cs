using System.Net;
using System.Security.Claims;
using Gr8B.Engine;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>Magazyn powiązań z ustawianą listą wyników oraz licznikiem zapytań.</summary>
internal sealed class FakeEmployeeLinks : IEmployeeLinkStore
{
    private readonly Dictionary<string, long[]> _byAccount = new();
    public int Calls;
    public void Link(string accountId, params long[] employees) => _byAccount[accountId] = employees;

    public Task<IReadOnlyList<long>> FindActiveEmployeeIdsAsync(string accountId, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult<IReadOnlyList<long>>(_byAccount.TryGetValue(accountId, out var ids) ? ids : Array.Empty<long>());
    }
}

// Kontroler próbny: akcje korzystają z kontraktu wykonawcy tak jak kontrolery biznesowe.
[Route("probe/actor")]
public class ProbeActorController : Controller
{
    private readonly IUserContextService _user;
    public ProbeActorController(IUserContextService user) => _user = user;

    [HttpGet("account")]
    public IActionResult Account() => Content("account:" + _user.RequireActor().AccountId);

    [HttpPost("employee")]
    public async Task<IActionResult> Employee() => Content("employee:" + await _user.RequireEmployeeRecIdAsync());
}

public class ActorContextTests
{
    private const string Pwd = "Test!2345abc";
    private const string Guid1 = "9f1c2d3e-ab12-4c5d-8e9f-0a1b2c3d4e5f";

    private static UserContextService Service(FakeEmployeeLinks links, string? accountId = Guid1, bool authenticated = true)
    {
        var http = new DefaultHttpContext();
        if (accountId != null)
            http.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, accountId), new Claim(ClaimTypes.Name, "tester@example.test")
            }, authenticated ? "test" : null));
        return new UserContextService(new HttpContextAccessor { HttpContext = http }, links);
    }

    [Fact]
    public async Task Account_id_stays_text_and_is_separate_from_the_employee_recid()
    {
        var links = new FakeEmployeeLinks();
        links.Link(Guid1, 42);
        var svc = Service(links);
        Assert.Equal(new Actor(Guid1, "tester@example.test"), svc.Current);
        Assert.Equal(Guid1, svc.RequireActor().AccountId);
        Assert.Equal(42L, await svc.GetEmployeeRecIdAsync());
        Assert.Equal(42L, await svc.RequireEmployeeRecIdAsync());
        Assert.Equal(1, links.Calls); // wynik zapamiętany w obrębie żądania
    }

    [Fact]
    public async Task No_account_means_no_actor_and_a_clear_refusal()
    {
        var svc = Service(new FakeEmployeeLinks(), accountId: null);
        Assert.Null(svc.Current);
        Assert.Null(await svc.GetEmployeeRecIdAsync());
        await Assert.ThrowsAsync<ActorRequirementException>(() => Task.FromResult(svc.RequireActor()));
        await Assert.ThrowsAsync<ActorRequirementException>(() => svc.RequireEmployeeRecIdAsync());
        // Niezalogowany principal z id w claimach nie jest wykonawcą.
        Assert.Null(Service(new FakeEmployeeLinks(), Guid1, authenticated: false).Current);
    }

    [Theory]
    [InlineData(new long[0])]
    [InlineData(new long[] { 11, 12 })]
    public async Task Missing_or_ambiguous_employee_link_is_a_refusal_not_a_substitute(long[] employees)
    {
        var links = new FakeEmployeeLinks();
        links.Link(Guid1, employees);
        var svc = Service(links);
        Assert.Null(await svc.GetEmployeeRecIdAsync());
        var ex = await Assert.ThrowsAsync<ActorRequirementException>(() => svc.RequireEmployeeRecIdAsync());
        Assert.Contains("nie jest jednoznacznie powiązane z pracownikiem", ex.Message);
        Assert.DoesNotContain("11", ex.Message.Replace(Guid1, ""));
    }

    [Fact]
    public async Task Explicit_scope_gives_background_work_an_actor_without_http_and_restores_the_previous_one()
    {
        var links = new FakeEmployeeLinks();
        var svc = new UserContextService(new HttpContextAccessor(), links); // brak HttpContext
        Assert.Null(svc.Current);
        using (svc.BeginScope(new Actor("job-account", "nightly"), 7))
        {
            Assert.Equal("job-account", svc.RequireActor().AccountId);
            Assert.Equal(7L, await svc.RequireEmployeeRecIdAsync());
            using (svc.BeginScope(new Actor("inner", null), null))
            {
                Assert.Equal("inner", svc.RequireActor().AccountId);
                await Assert.ThrowsAsync<ActorRequirementException>(() => svc.RequireEmployeeRecIdAsync());
            }
            Assert.Equal("job-account", svc.RequireActor().AccountId);
            // Zakres płynie z wykonaniem asynchronicznym (zadanie w tle).
            Assert.Equal("job-account", await Task.Run(() => svc.RequireActor().AccountId));
        }
        Assert.Null(svc.Current);
        Assert.Equal(0, links.Calls);
        Assert.Throws<ArgumentException>(() => svc.BeginScope(new Actor(" ", null)));
    }

    [Fact]
    public async Task Employee_requiring_action_without_a_link_returns_403_with_a_clear_message_and_with_a_link_succeeds()
    {
        var links = new FakeEmployeeLinks();
        using var f = new AppFactory(withProbe: true, configure: s =>
        {
            s.RemoveAll<IEmployeeLinkStore>();
            s.AddSingleton<IEmployeeLinkStore>(links);
        });
        await f.InitializeAuthAsync();
        var id = await f.SeedUserAsync("alice", Pwd);
        Assert.False(long.TryParse(id, out _)); // konto Identity ma nienumeryczne id
        var client = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, "alice", Pwd)).StatusCode);
        var token = MetaToken(await client.GetStringAsync("/Home/Privacy"));

        Assert.Equal("account:" + id, await client.GetStringAsync("/probe/actor/account"));

        async Task<HttpResponseMessage> PostEmployee()
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/probe/actor/employee");
            req.Headers.Add("RequestVerificationToken", token);
            return await client.SendAsync(req);
        }

        var refused = await PostEmployee();
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Contains("nie jest jednoznacznie powiązane z pracownikiem", await refused.Content.ReadAsStringAsync());

        links.Link(id, 321);
        var ok = await PostEmployee();
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("employee:321", await ok.Content.ReadAsStringAsync());
    }
}