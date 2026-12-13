using Gr8B.Controllers;
using Gr8B.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-012 na rzeczywistym PostgreSQL: dwie spółki w jednej bazie (bez EF InMemory), zapis obcych referencji
/// pozycji, utrata aktualizacji pozycji oraz równoległe operacje administracyjne na spółce i członkostwie.
/// </summary>
public class PostgreSqlCompanyIsolationTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Line_must_belong_to_the_company_of_its_quotation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var q1 = await db.AddQuotationAsync("DEV1", "L-1", f.Cust1, null);
        var q2 = await db.AddQuotationAsync("DEV2", "L-2", f.Cust2, null);

        await db.AddLineAsync("DEV1", q1, 1);
        await db.AddLineAsync("DEV2", q2, 1);

        // Pozycja spółki DEV1 pod nagłówkiem spółki DEV2 (i odwrotnie): odrzuca baza.
        var foreign = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddLineAsync("DEV1", q2, 2));
        Assert.Equal("FK_SalesQuotationLine_SalesQuotation", ((PostgresException)foreign.InnerException!).ConstraintName);
        var reverse = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddLineAsync("DEV2", q1, 2));
        Assert.Equal("FK_SalesQuotationLine_SalesQuotation", ((PostgresException)reverse.InnerException!).ConstraintName);
        // Nieistniejący nagłówek i nieistniejąca spółka: bez sierot.
        var missing = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddLineAsync("DEV1", long.MaxValue, 3));
        Assert.Equal("23503", ((PostgresException)missing.InnerException!).SqlState);
        var company = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddLineAsync("NOPE", q1, 4));
        Assert.Equal("23503", ((PostgresException)company.InnerException!).SqlState);

        await using var verify = db.NewApp();
        Assert.Equal(2, await verify.SalesQuotationLines.CountAsync());
        Assert.Equal(1, await verify.SalesQuotationLines.CountAsync(l => l.DataAreaId == "DEV1" && l.QuotationId == q1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Inline_line_update_detects_lost_updates_and_is_scoped_to_the_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var q1 = await db.AddQuotationAsync("DEV1", "U-1", f.Cust1, null);
        var line = await db.AddLineAsync("DEV1", q1, 1);
        uint version;
        await using (var read = db.NewApp())
            version = (await read.SalesQuotationLines.SingleAsync(l => l.RecId == line)).Version;

        // Dwie sesje edytują tę samą wersję pozycji: pierwsza wygrywa, druga dostaje kontrolowany konflikt.
        await using (var a = db.NewApp())
        {
            var result = await new SalesQuotationTablesController.SalesQuotationTablesAjaxController(a, new FixedCompanyContext("DEV1"))
                .UpdateLineInline(line, 2m, 10m, 0m, version);
            Assert.IsType<JsonResult>(result);
        }
        await using (var b = db.NewApp())
        {
            var result = await new SalesQuotationTablesController.SalesQuotationTablesAjaxController(b, new FixedCompanyContext("DEV1"))
                .UpdateLineInline(line, 99m, 10m, 0m, version);
            Assert.IsType<ConflictObjectResult>(result);
        }
        await using (var verify = db.NewApp())
        {
            var stored = await verify.SalesQuotationLines.SingleAsync(l => l.RecId == line);
            Assert.Equal(2m, stored.SalesQty);
            Assert.NotEqual(version, stored.Version);
        }

        // Spółka DEV2 nie widzi pozycji spółki DEV1 w tej samej bazie, także przy aktualnej wersji.
        await using (var c = db.NewApp())
        {
            uint current = (await c.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == line)).Version;
            var result = await new SalesQuotationTablesController.SalesQuotationTablesAjaxController(c, new FixedCompanyContext("DEV2"))
                .UpdateLineInline(line, 5m, 10m, 0m, current);
            Assert.IsType<NotFoundResult>(result);
        }
        await using (var verify = db.NewApp())
            Assert.Equal(2m, (await verify.SalesQuotationLines.SingleAsync(l => l.RecId == line)).SalesQty);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Administrative_actions_require_the_version_of_the_page_and_refuse_stale_forms(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        long companyId;
        await using (var read = db.NewApp())
            companyId = (await read.Companies.SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
        await using (var auth = db.NewAuth())
        {
            foreach (var id in new[] { "member-1", "member-2" })
                auth.Users.Add(new Gr8B.Models.Identity.ApplicationUser { Id = id, UserName = id, NormalizedUserName = id.ToUpperInvariant(), SecurityStamp = id });
            await auth.SaveChangesAsync();
        }

        // Akcje wykonywane na prawdziwych kontrolerach, każda na świeżym kontekście jak osobne żądanie HTTP.
        async Task<IActionResult> Act(Func<CompaniesController, Task<IActionResult>> action)
        {
            await using var app = db.NewApp();
            await using var auth = db.NewAuth();
            var users = new Microsoft.AspNetCore.Identity.UserManager<Gr8B.Models.Identity.ApplicationUser>(
                new Microsoft.AspNetCore.Identity.EntityFrameworkCore.UserStore<Gr8B.Models.Identity.ApplicationUser>(auth),
                null!, null!, null!, null!, null!, null!, null!, NullLogger<Microsoft.AspNetCore.Identity.UserManager<Gr8B.Models.Identity.ApplicationUser>>.Instance);
            return await action(new CompaniesController(app, users, NullLogger<CompaniesController>.Instance));
        }
        async Task<uint> CompanyVersion() { await using var a = db.NewApp(); return (await a.Companies.AsNoTracking().SingleAsync(c => c.RecId == companyId)).Version; }
        async Task<uint> MemberVersion(string user) { await using var a = db.NewApp(); return (await a.CompanyMemberships.AsNoTracking().SingleAsync(m => m.CompanyRecId == companyId && m.UserId == user)).Version; }
        async Task<bool> IsActive() { await using var a = db.NewApp(); return (await a.Companies.AsNoTracking().SingleAsync(c => c.RecId == companyId)).IsActive; }
        async Task<DateTime?> Revoked(string user) { await using var a = db.NewApp(); return (await a.CompanyMemberships.AsNoTracking().SingleAsync(m => m.CompanyRecId == companyId && m.UserId == user)).RevokedDateTime; }

        // Spółka: brak tokenu = 400 bez zapisu; stara strona po nowszej operacji = 409; aktualny token przechodzi.
        var page = await CompanyVersion();
        Assert.IsType<BadRequestObjectResult>(await Act(c => c.SetActive(companyId, false, null)));
        Assert.True(await IsActive());
        Assert.IsType<RedirectToActionResult>(await Act(c => c.SetActive(companyId, false, page)));
        Assert.False(await IsActive());
        Assert.IsType<ConflictObjectResult>(await Act(c => c.SetActive(companyId, true, page)));
        Assert.False(await IsActive());
        var current = await CompanyVersion();
        Assert.IsType<RedirectToActionResult>(await Act(c => c.SetActive(companyId, true, current)));
        Assert.True(await IsActive());

        // Członkostwo: nowy wiersz powstaje bez tokenu (idempotentnie), kolejne akcje wymagają tokenu wiersza.
        Assert.IsType<RedirectToActionResult>(await Act(c => c.Grant(companyId, "member-1", null)));
        Assert.IsType<BadRequestObjectResult>(await Act(c => c.Grant(companyId, "member-1", null)));
        Assert.IsType<BadRequestObjectResult>(await Act(c => c.Revoke(companyId, "member-1", null)));
        Assert.Null(await Revoked("member-1"));

        var stale = await MemberVersion("member-1");
        Assert.IsType<RedirectToActionResult>(await Act(c => c.Revoke(companyId, "member-1", stale)));
        Assert.NotNull(await Revoked("member-1"));
        // Stara strona (sprzed cofnięcia) nie nadaje ani nie cofa ponownie: 409, stan bez zmian.
        Assert.IsType<ConflictObjectResult>(await Act(c => c.Grant(companyId, "member-1", stale)));
        Assert.IsType<ConflictObjectResult>(await Act(c => c.Revoke(companyId, "member-1", stale)));
        Assert.NotNull(await Revoked("member-1"));
        var revokedVersion = await MemberVersion("member-1");
        Assert.IsType<RedirectToActionResult>(await Act(c => c.Grant(companyId, "member-1", revokedVersion)));
        Assert.Null(await Revoked("member-1"));

        // Brak członkostwa nadal jest 404, a nieistniejące konto nie tworzy wiersza.
        Assert.IsType<NotFoundResult>(await Act(c => c.Revoke(companyId, "member-2", 1)));
        Assert.IsType<NotFoundResult>(await Act(c => c.Grant(companyId, "nobody", null)));

        // Równoległe nadanie tego samego nowego członkostwa: baza odrzuca duplikat (23505), akcja kończy się idempotentnie.
        await using (var a = db.NewApp())
        {
            a.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = companyId, UserId = "member-2", CreatedDateTime = DateTime.UtcNow });
            await a.SaveChangesAsync();
        }
        await using (var dup = db.NewApp())
        {
            dup.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = companyId, UserId = "member-2", CreatedDateTime = DateTime.UtcNow });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => dup.SaveChangesAsync());
            Assert.Equal("23505", ((PostgresException)ex.InnerException!).SqlState);
        }
    }
}