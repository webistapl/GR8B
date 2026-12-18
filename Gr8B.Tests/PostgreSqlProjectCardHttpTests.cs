using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Data;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-029: odnośniki z karty projektu otwierają dokumenty spółki projektu także po zmianie aktywnej spółki w drugiej karcie przeglądarki.</summary>
public class PostgreSqlProjectCardHttpTests
{
    private const string Pwd = "Tests-Passw0rd!";

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_card_links_open_documents_in_the_project_company_after_switching_company_in_another_tab(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        var order = await db.AddOrderAsync("DEV1", "SO-LINK", f.Cust1, f.Proj1, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "Q-LINK", f.Cust1, f.Proj1);
        string email;
        long dev1, dev2;
        await using (var read = db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == employee)).Email!;
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
            dev2 = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV2")).RecId;
        }
        var user = email.Split('@')[0];

        using var factory = new AppFactory(configure: services =>
        {
            PostgreSqlOrderHttpTests.UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            PostgreSqlOrderHttpTests.UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var accountId = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        await factory.SetMembershipAsync(accountId, dev1, true);
        await factory.SetMembershipAsync(accountId, dev2, true);

        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        async Task SelectAsync(string company)
        {
            var page = await client.GetStringAsync("/Company/Select");
            var r = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
            { ["company"] = company, ["returnUrl"] = "/", ["__RequestVerificationToken"] = FormToken(page) }));
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        }

        // Karta 1: projekt spółki DEV1.
        await SelectAsync("DEV1");
        var cardResponse = await client.GetAsync($"/ProjTables/Details/{f.Proj1}?company=DEV1");
        Assert.Equal(HttpStatusCode.OK, cardResponse.StatusCode);
        var card = WebUtility.HtmlDecode(await cardResponse.Content.ReadAsStringAsync());
        var orderLink = Regex.Match(card, "href=\"(/SalesOrders/Details/" + order + "[^\"]*)\"").Groups[1].Value;
        var quotationLink = Regex.Match(card, "href=\"(/SalesQuotationTables/Details/" + quotation + "[^\"]*)\"").Groups[1].Value;
        Assert.Contains("company=DEV1", orderLink);
        Assert.Contains("company=DEV1", quotationLink);
        // TSK-030: karta pokazuje rozłączne mierniki i przegląd zamknięcia (zamówienie robocze jest otwartą częścią projektu).
        Assert.Contains("id=\"project-measures\"", card);
        Assert.Contains("data-measure=\"CONTRACTED\"", card);
        Assert.Contains("data-close-issue=\"DRAFT_ORDER\"", card);

        // Karta 2: aktywna spółka (cookie) zmieniona na DEV2; link z karty 1 nadal otwiera dokument DEV1.
        await SelectAsync("DEV2");
        var openedOrder = await client.GetAsync(orderLink);
        Assert.Equal(HttpStatusCode.OK, openedOrder.StatusCode);
        var orderHtml = await openedOrder.Content.ReadAsStringAsync();
        Assert.Contains("name=\"company-context\" content=\"DEV1\"", orderHtml);
        var openedQuotation = await client.GetAsync(quotationLink);
        Assert.Equal(HttpStatusCode.OK, openedQuotation.StatusCode);
        Assert.Contains("name=\"company-context\" content=\"DEV1\"", await openedQuotation.Content.ReadAsStringAsync());

        // Ten sam adres bez jawnej spółki trafia w aktywną DEV2 i nie ujawnia dokumentu DEV1.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/SalesOrders/Details/{order}")).StatusCode);
    }
}
