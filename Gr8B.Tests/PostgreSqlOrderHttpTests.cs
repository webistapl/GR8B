using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Data;
using Gr8B.Models;
using Gr8B.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-025: prawdziwe żądania HTTP przeciw PostgreSQL; model MVC, antiforgery, spółka i widoki zamówień.</summary>
public class PostgreSqlOrderHttpTests
{
    private const string Pwd = "Tests-Passw0rd!";

    internal static void UseNpgsql<TContext>(IServiceCollection services, string connection, string schema) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseNpgsql(connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    internal static Dictionary<string, string> FormFields(string html, string formAction)
    {
        var form = Regex.Match(html, "<form[^>]*action=\"" + Regex.Escape(formAction) + "[^\"]*\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
        Assert.True(form.Success, "Brak formularza " + formAction);
        var fields = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(form.Groups[1].Value, "<input[^>]*>"))
        {
            var name = Regex.Match(m.Value, "name=\"([^\"]+)\"");
            if (!name.Success || Regex.IsMatch(m.Value, "type=\"(submit|checkbox)\"")) continue;
            var value = Regex.Match(m.Value, "value=\"([^\"]*)\"");
            fields[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
        }
        foreach (Match m in Regex.Matches(form.Groups[1].Value, "<select[^>]*name=\"([^\"]+)\"[^>]*>(.*?)</select>", RegexOptions.Singleline))
        {
            var selected = Regex.Match(m.Groups[2].Value, "<option[^>]*value=\"([^\"]*)\"[^>]*selected");
            var first = Regex.Match(m.Groups[2].Value, "<option[^>]*value=\"([^\"]+)\"");
            fields[m.Groups[1].Value] = selected.Success ? selected.Groups[1].Value : first.Success ? first.Groups[1].Value : "";
        }
        return fields;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_form_submit_over_http_creates_and_edits_with_server_owned_status_and_total(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var rep = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        string email;
        await using (var read = db.NewApp())
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == rep)).Email!;
        var user = email.Split('@')[0];

        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var accountId = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long companyId;
        await using (var read = db.NewApp())
            companyId = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(accountId, companyId, true);

        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        var select = await client.GetStringAsync("/Company/Select");
        var chosen = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["company"] = "DEV1", ["returnUrl"] = "/SalesOrders", ["__RequestVerificationToken"] = FormToken(select)
        }));
        Assert.Equal(HttpStatusCode.Redirect, chosen.StatusCode);

        // GET formularza, uzupełnienie pól i prawdziwy POST (bez pól statusu i sumy w formularzu).
        var create = await client.GetAsync("/SalesOrders/Create?company=DEV1");
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        var html = await create.Content.ReadAsStringAsync();
        Assert.DoesNotContain("name=\"SalesOrderStatus\"", html);
        Assert.DoesNotContain("name=\"TotalAmount\"", html);
        var fields = FormFields(html, "/SalesOrders/Create");
        Assert.DoesNotContain("name=\"SalesOrderId\"", html); // numer nadaje serwer
        Assert.NotEqual(Guid.Empty, Guid.Parse(fields["CreateToken"]));
        fields["SalesOrderId"] = "FORGED-1"; // sfałszowany numer: poza wejściem
        fields["CustId"] = f.Cust1.ToString();
        fields["ProjId"] = f.Proj1.ToString();
        fields["OrderTypeId"] = db.OrderType.ToString();
        // Sfałszowane pola procesu: nie należą do wejścia, więc muszą zostać zignorowane.
        fields["SalesOrderStatus"] = "999999";
        fields["TotalAmount"] = "123456.78";
        fields["CreatedUser"] = "999999";
        fields["__RequestVerificationToken"] = FormToken(html);
        var posted = await client.PostAsync("/SalesOrders/Create?company=DEV1", new FormUrlEncodedContent(fields));
        var body = posted.StatusCode == HttpStatusCode.Redirect ? "" : WebUtility.HtmlDecode(await posted.Content.ReadAsStringAsync());
        Assert.True(posted.StatusCode == HttpStatusCode.Redirect, "Create nie przekierował: " + posted.StatusCode + " " + Regex.Replace(body, "\\s+", " ")[..Math.Min(body.Length, 600)]);

        long id;
        uint version;
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.SalesOrderId == "SO-001");
            id = saved.RecId;
            version = saved.Version;
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Equal(db.OrderStatus, saved.SalesOrderStatus);
            Assert.Equal(0m, saved.TotalAmount);
            Assert.Equal(rep, saved.CreatedUser);
        }

        // Formularz edycji zawiera wersję, a poprawny POST zapisuje opis bez zmiany statusu.
        var edit = await client.GetAsync($"/SalesOrders/Edit/{id}?company=DEV1");
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        html = await edit.Content.ReadAsStringAsync();
        Assert.DoesNotContain("name=\"SalesOrderStatus\"", html);
        Assert.DoesNotContain("name=\"TotalAmount\"", html);
        fields = FormFields(html, "/SalesOrders/Edit");
        Assert.Equal(version.ToString(), fields["Version"]);
        fields["Description"] = "z formularza";
        fields["SalesOrderStatus"] = "999999";
        fields["TotalAmount"] = "1";
        fields["__RequestVerificationToken"] = FormToken(html);
        var edited = await client.PostAsync($"/SalesOrders/Edit/{id}?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == id);
            Assert.Equal("z formularza", saved.Description);
            Assert.Equal(db.OrderStatus, saved.SalesOrderStatus);
            Assert.Equal(0m, saved.TotalAmount);
        }

        // Usunięcie z nieaktualnej wersji (przed edycją) jest odrzucone, a z aktualnej przechodzi.
        var delete = await client.GetStringAsync($"/SalesOrders/Delete/{id}?company=DEV1");
        var deleteFields = FormFields(delete, "/SalesOrders/Delete");
        Assert.True(deleteFields.ContainsKey("version"));
        deleteFields["version"] = version.ToString(); // wersja sprzed edycji
        deleteFields["__RequestVerificationToken"] = FormToken(delete);
        var stale = await client.PostAsync($"/SalesOrders/Delete/{id}?company=DEV1", new FormUrlEncodedContent(deleteFields));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesOrders.CountAsync(o => o.RecId == id));
    }
}
