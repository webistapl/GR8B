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
    public async Task Administrative_operations_on_company_and_membership_do_not_lose_updates(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        long companyId, membershipId;
        await using (var seed = db.NewApp())
        {
            companyId = (await seed.Companies.SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
            var membership = new CompanyMembership { CompanyRecId = companyId, UserId = "member-account", CreatedDateTime = DateTime.UtcNow };
            seed.CompanyMemberships.Add(membership);
            await seed.SaveChangesAsync();
            membershipId = membership.RecId;
        }
        uint staleVersion;
        await using (var read = db.NewApp())
            staleVersion = (await read.Companies.AsNoTracking().SingleAsync(c => c.RecId == companyId)).Version;

        static CompaniesController Controller(AppDbContext app) => new(app, null!, NullLogger<CompaniesController>.Instance);

        // Aktualna wersja: dezaktywacja przechodzi i zmienia token.
        await using (var a = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await Controller(a).SetActive(companyId, false, staleVersion));
        // Druga operacja z tą samą (już nieaktualną) wersją: konflikt, spółka zostaje nieaktywna.
        await using (var b = db.NewApp())
            Assert.IsType<ConflictObjectResult>(await Controller(b).SetActive(companyId, true, staleVersion));
        await using (var verify = db.NewApp())
        {
            var company = await verify.Companies.SingleAsync(c => c.RecId == companyId);
            Assert.False(company.IsActive);
            Assert.NotEqual(staleVersion, company.Version);
        }

        // Cofnięcie członkostwa: dwie równoległe sesje wczytują ten sam wiersz, druga zapisuje po pierwszej.
        await using (var a = db.NewApp())
        await using (var b = db.NewApp())
        {
            var first = await a.CompanyMemberships.SingleAsync(m => m.RecId == membershipId);
            var second = await b.CompanyMemberships.SingleAsync(m => m.RecId == membershipId);
            first.RevokedDateTime = DateTime.UtcNow;
            await a.SaveChangesAsync();
            second.RevokedDateTime = DateTime.UtcNow.AddMinutes(1); // równoległa zmiana tego samego wiersza na nieaktualnym stanie
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
        }
        await using (var verify = db.NewApp())
            Assert.NotNull((await verify.CompanyMemberships.SingleAsync(m => m.RecId == membershipId)).RevokedDateTime);

        // Powtórne cofnięcie jest idempotentne, a duplikat członkostwa odrzuca baza.
        await using (var a = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await Controller(a).Revoke(companyId, "member-account"));
        await using (var dup = db.NewApp())
        {
            dup.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = companyId, UserId = "member-account", CreatedDateTime = DateTime.UtcNow });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => dup.SaveChangesAsync());
            Assert.Equal("23505", ((PostgresException)ex.InnerException!).SqlState);
        }
    }
}
