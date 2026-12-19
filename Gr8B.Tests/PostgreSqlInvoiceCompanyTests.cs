using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using System.Net;
using System.Text.RegularExpressions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>
/// TSK-011: faktury robocze należą do spółki. Na rzeczywistym PostgreSQL sprawdzamy złożone klucze (klient, projekt,
/// zamówienie, pozycja i nagłówek), numer unikalny w spółce oraz kontroler: odczyt i zapis tylko we własnej spółce,
/// referencje z obcej spółki odrzucone, pola serwerowe nieprzyjmowane z formularza i konflikt wersji. Źródło pozycji
/// (pozycja zamówienia) jest związane z zamówieniem nagłówka, oferta ze spółką, a kolizja numeru wraca jako komunikat.
/// </summary>
public class PostgreSqlInvoiceCompanyTests
{
    private sealed record World(PostgreSqlCompanyKeysTests.TemporaryDb Db, PostgreSqlCompanyKeysTests.Fixtures F, long Employee,
        long Order1, long Order2, UserContextService User);

    private static async Task<World> SetupAsync(string variable)
    {
        var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var proj2 = await db.AddProjectAsync("DEV2", "P-2", f.Cust2);
        var order1 = await db.AddOrderAsync("DEV1", "SO-1", f.Cust1, f.Proj1, employee);
        var order2 = await db.AddOrderAsync("DEV2", "SO-2", f.Cust2, proj2, employee);
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        return new World(db, f, employee, order1, order2, user);
    }

    private static async Task<long> AddInvoiceAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string company, string number,
        long cust, long employee, long? project = null, long? order = null)
    {
        await using var app = db.NewApp();
        var invoice = new SalesInvoiceTable
        {
            DataAreaId = company, InvoiceId = number, InvoiceDate = new DateOnly(2026, 12, 18), DueDate = new DateOnly(2027, 1, 18),
            CurrencyCode = db.Currency, CustId = cust, ProjectId = project, SalesOrderId = order, CreatedBy = employee
        };
        app.SalesInvoiceTables.Add(invoice);
        await app.SaveChangesAsync();
        return invoice.RecId;
    }

    /// <summary>
    /// Faktura sprzed migracji InvoiceRequiresOrderProject (zamówienie bez projektu): takie wiersze zostają w bazie bez zmian,
    /// ale nowych już się nie tworzy, więc wstawiamy je z wyłączonym tylko tym jednym wyzwalaczem.
    /// </summary>
    internal static async Task<long> AddLegacyInvoiceAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string company, string number,
        long cust, long employee, long order)
    {
        await using var conn = new NpgsqlConnection(db.ConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await new NpgsqlCommand("""ALTER TABLE erp."SalesInvoiceTable" DISABLE TRIGGER "tr_SalesInvoiceTable_OrderRequiresProject" """, conn, tx).ExecuteNonQueryAsync();
        var id = (long)(await new NpgsqlCommand($"""
            INSERT INTO erp."SalesInvoiceTable" ("DataAreaId", "InvoiceId", "InvoiceDate", "DueDate", "CurrencyCode", "CustId", "ProjectId",
                "SalesOrderId", "NetAmount", "TaxAmount", "GrossAmount", "CreatedBy")
            VALUES ('{company}', '{number}', DATE '2026-12-18', DATE '2027-01-18', {db.Currency}, {cust}, NULL, {order}, 0, 0, 0, {employee})
            RETURNING "RecId"
            """, conn, tx).ExecuteScalarAsync())!;
        await new NpgsqlCommand("""ALTER TABLE erp."SalesInvoiceTable" ENABLE TRIGGER "tr_SalesInvoiceTable_OrderRequiresProject" """, conn, tx).ExecuteNonQueryAsync();
        await tx.CommitAsync();
        return id;
    }

    private static async Task<string> ConstraintAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAsync<DbUpdateException>(action);
        return ((PostgresException)ex.InnerException!).ConstraintName ?? ((PostgresException)ex.InnerException!).SqlState;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_foreign_references_duplicate_numbers_and_foreign_lines(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;

        var inv1 = await AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);

        // Klient, projekt i zamówienie z innej spółki: odrzuca baza (złożone FK).
        Assert.Equal("FK_SalesInvoiceTable_CustTable", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust2, w.Employee)));
        Assert.Equal("FK_SalesInvoiceTable_ProjTable", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV2", "FV-2", w.F.Cust2, w.Employee, project: w.F.Proj1)));
        Assert.Equal("FK_SalesInvoiceTable_SalesOrder", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust1, w.Employee, order: w.Order2)));
        Assert.Equal("FK_SalesInvoiceTable_Company", await ConstraintAsync(() => AddInvoiceAsync(db, "NOPE", "FV-2", w.F.Cust1, w.Employee)));

        // Numer jest unikalny w spółce, a ten sam numer w drugiej spółce jest dozwolony.
        Assert.Equal("UQ_SalesInvoiceTable_Company_InvoiceId", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee)));
        var inv2 = await AddInvoiceAsync(db, "DEV2", "FV-1", w.F.Cust2, w.Employee);

        // Pozycja musi mieć spółkę nagłówka, a jej projekt - tę samą spółkę.
        long lineType, lineStatus, unit;
        await using (var seed = db.NewApp())
        {
            var t = new InvoiceLineType { TypeCode = "T", TypeName = "Towar", IsTaxable = true };
            var st = new InvoiceLineStatus { StatusCode = "OPEN", StatusName = "Open", IsActive = true, IsDefault = true, CreatedDateTime = DateTime.UtcNow };
            var u = new UnitTable { UnitId = "szt", UnitName = "sztuka", IsActive = true };
            seed.AddRange(t, st, u);
            await seed.SaveChangesAsync();
            (lineType, lineStatus, unit) = (t.RecId, st.RecId, u.RecId);
        }
        async Task AddLine(string company, long invoice, int no, long? project = null)
        {
            await using var app = db.NewApp();
            app.SalesInvoiceLines.Add(new SalesInvoiceLine
            {
                DataAreaId = company, InvoiceId = invoice, LineNumber = no, LineTypeId = lineType, LineStatusId = lineStatus, UnitId = unit,
                Description = "Pozycja", Quantity = 1, UnitPrice = 1, NetAmount = 1, GrossAmount = 1,
                CurrencyId = db.Currency, ProjectId = project, CreatedBy = w.Employee, CreatedDateTime = DateTime.UtcNow
            });
            await app.SaveChangesAsync();
        }
        await AddLine("DEV1", inv1, 1);
        await AddLine("DEV2", inv2, 1);
        Assert.Equal("FK_SalesInvoiceLine_SalesInvoice", await ConstraintAsync(() => AddLine("DEV1", inv2, 5)));
        Assert.Equal("FK_SalesInvoiceLine_SalesInvoice", await ConstraintAsync(() => AddLine("DEV2", inv1, 5)));
        Assert.Equal("FK_SalesInvoiceLine_Project", await ConstraintAsync(() => AddLine("DEV2", inv2, 2, w.F.Proj1)));
        await using var verify = db.NewApp();
        Assert.Equal(2, await verify.SalesInvoiceLines.CountAsync());
    }

    private static async Task<(long LineType, long LineStatus, long Unit)> InvoiceLineFixturesAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var seed = db.NewApp();
        var t = new InvoiceLineType { TypeCode = "T", TypeName = "Towar", IsTaxable = true };
        var st = new InvoiceLineStatus { StatusCode = "OPEN", StatusName = "Open", IsActive = true, IsDefault = true, CreatedDateTime = DateTime.UtcNow };
        var u = new UnitTable { UnitId = "fv-szt", UnitName = "sztuka (faktura)", IsActive = true };
        seed.AddRange(t, st, u);
        await seed.SaveChangesAsync();
        return (t.RecId, st.RecId, u.RecId);
    }

    private static async Task<long> AddOrderLineAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, long order, long item, int no)
    {
        await using var app = db.NewApp();
        var line = new SalesOrderLine { SalesOrderId = order, LineNumber = no, ItemId = item, Qty = 1m, SalesPrice = 1m, TotalLineAmount = 1m };
        app.SalesOrderLines.Add(line);
        await app.SaveChangesAsync();
        return line.RecId;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_ties_line_sources_to_the_header_order_and_the_quotation_to_the_company(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;

        // Oferta: tylko z własnej spółki i istniejąca (złożony FK), także z pominięciem kontrolera.
        var quotation2 = await db.AddQuotationAsync("DEV2", "Q-2", w.F.Cust2, null);
        var item = await db.ItemAsync();
        async Task<long> AddWithQuotation(long quotation)
        {
            await using var app = db.NewApp();
            var invoice = new SalesInvoiceTable { DataAreaId = "DEV1", InvoiceId = "FV-Q" + quotation, InvoiceDate = new DateOnly(2026, 12, 18),
                DueDate = new DateOnly(2027, 1, 18), CurrencyCode = db.Currency, CustId = w.F.Cust1, SalesQuotationId = quotation, CreatedBy = w.Employee };
            app.SalesInvoiceTables.Add(invoice);
            await app.SaveChangesAsync();
            return invoice.RecId;
        }
        Assert.Equal("FK_SalesInvoiceTable_SalesQuotation", await ConstraintAsync(() => AddWithQuotation(quotation2)));
        Assert.Equal("FK_SalesInvoiceTable_SalesQuotation", await ConstraintAsync(() => AddWithQuotation(987654321)));

        // Źródło pozycji: pozycja zamówienia nagłówka tej samej spółki. Inne zamówienie tej spółki, zamówienie obcej
        // spółki ani pozycja bez zamówienia nie przechodzą przez bazę.
        var order3 = await db.AddOrderAsync("DEV1", "SO-3", w.F.Cust1, w.F.Proj1, w.Employee);
        var line1 = await AddOrderLineAsync(db, w.Order1, item, 1);
        var line2 = await AddOrderLineAsync(db, w.Order2, await db.ItemAsync("DEV2"), 1);
        var line3 = await AddOrderLineAsync(db, order3, item, 1);
        var invoice1 = await AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);
        var (lineType, lineStatus, unit) = await InvoiceLineFixturesAsync(db);
        async Task AddLine(int no, long? order, long? orderLine)
        {
            await using var app = db.NewApp();
            app.SalesInvoiceLines.Add(new SalesInvoiceLine
            {
                DataAreaId = "DEV1", InvoiceId = invoice1, LineNumber = no, LineTypeId = lineType, LineStatusId = lineStatus, UnitId = unit,
                Description = "Pozycja", Quantity = 1, UnitPrice = 1, NetAmount = 1, GrossAmount = 1, CurrencyId = db.Currency,
                SalesOrderId = order, SalesOrderLineId = orderLine, CreatedBy = w.Employee, CreatedDateTime = DateTime.UtcNow
            });
            await app.SaveChangesAsync();
        }
        await AddLine(1, w.Order1, line1);
        Assert.Equal("FK_SalesInvoiceLine_SalesOrderLine", await ConstraintAsync(() => AddLine(2, w.Order1, line3)));
        Assert.Equal("FK_SalesInvoiceLine_InvoiceOrder", await ConstraintAsync(() => AddLine(3, order3, line3)));
        Assert.Equal("FK_SalesInvoiceLine_InvoiceOrder", await ConstraintAsync(() => AddLine(4, w.Order2, line2)));
        Assert.Equal("CK_SalesInvoiceLine_OrderLineHasOrder", await ConstraintAsync(() => AddLine(5, null, line1)));

        // Zmiana zamówienia nagłówka odcięłaby pozycję od źródła: baza odmawia, a kontroler zgłasza błąd walidacji.
        await using (var app = db.NewApp())
        {
            var header = await app.SalesInvoiceTables.SingleAsync(i => i.RecId == invoice1);
            header.SalesOrderId = order3;
            Assert.Equal("FK_SalesInvoiceLine_InvoiceOrder", await ConstraintAsync(() => app.SaveChangesAsync()));
        }
        using (w.User.BeginScope(new Actor("acct", "tester"), w.Employee))
        {
            SalesInvoiceTable stored;
            await using (var read = db.NewApp())
                stored = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == invoice1);
            await using var app = db.NewApp();
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(invoice1, stored.Version, Form(w, "FV-1", w.F.Cust1, w.F.Proj1, order3)));
            Assert.Contains(controller.ModelState[nameof(SalesInvoiceTable.SalesOrderId)]!.Errors, e => e.ErrorMessage.Contains("pozycje z zamówienia"));
        }

        // Usunięcie nagłówka usuwa jego pozycje (oba FK do nagłówka kaskadowe).
        await using (var app = db.NewApp())
        {
            app.SalesInvoiceTables.Remove(await app.SalesInvoiceTables.SingleAsync(i => i.RecId == invoice1));
            await app.SaveChangesAsync();
        }
        await using (var read = db.NewApp())
            Assert.Equal(0, await read.SalesInvoiceLines.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Draft_form_ignores_forged_statuses_amounts_and_unsupported_references(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);
        var quotation = await db.AddQuotationAsync("DEV1", "Q-1", w.F.Cust1, null);

        SalesInvoiceTable Forged(string notes)
        {
            var f = Form(w, "FV-F", w.F.Cust1);
            f.Notes = notes;
            f.InvoiceStatus = 3; f.PaymentStatus = 3; f.ApprovalStatus = 2; f.TaxCompliance = 2;
            f.NetAmount = 500m; f.TaxAmount = 115m; f.GrossAmount = 615m; f.PaidAmount = 615m; f.OutstandingAmount = 0m; f.DiscountTotal = 7m;
            f.PostingDate = new DateOnly(2026, 12, 1); f.IsElectronic = true;
            f.SalesQuotationId = quotation; f.SalesAgreementId = 1; f.DeliveryNoteId = 1; f.ShipToId = 1; f.ContactPersonId = 1; f.CostCenterId = 1;
            return f;
        }
        static void AssertServerState(SalesInvoiceTable saved)
        {
            Assert.Null(saved.InvoiceStatus); Assert.Null(saved.PaymentStatus); Assert.Null(saved.ApprovalStatus); Assert.Null(saved.TaxCompliance);
            Assert.Equal(0m, saved.NetAmount); Assert.Equal(0m, saved.TaxAmount); Assert.Equal(0m, saved.GrossAmount);
            Assert.Equal(0m, saved.PaidAmount); Assert.Null(saved.OutstandingAmount); Assert.Equal(0m, saved.DiscountTotal);
            Assert.Null(saved.PostingDate); Assert.False(saved.IsElectronic);
            Assert.Null(saved.SalesQuotationId); Assert.Null(saved.SalesAgreementId); Assert.Null(saved.DeliveryNoteId);
            Assert.Null(saved.ShipToId); Assert.Null(saved.ContactPersonId); Assert.Null(saved.CostCenterId);
        }

        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Create(Forged("create")));
        SalesInvoiceTable saved;
        await using (var read = db.NewApp())
            saved = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-F");
        Assert.Equal("create", saved.Notes);
        AssertServerState(saved);

        // Edycja nie zmienia stanu ani kwot ustalonych przez serwer.
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Edit(saved.RecId, saved.Version, Forged("edit")));
        await using (var read = db.NewApp())
            saved = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-F");
        Assert.Equal("edit", saved.Notes);
        AssertServerState(saved);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Customer_project_and_order_of_the_invoice_must_belong_together(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);
        var custB = await db.AddCustomerAsync("DEV1", "C1B");
        var projB = await db.AddProjectAsync("DEV1", "P-CB", custB);

        async Task<IEnumerable<string>> Refused(SalesInvoiceTable form)
        {
            await using var app = db.NewApp();
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Create(form));
            return controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
        }
        // Zamówienie innego klienta, projekt innego klienta, faktura zamówienia bez jego projektu albo z innym projektem.
        Assert.Contains("Zamówienie dotyczy innego klienta niż faktura.", await Refused(Form(w, "FV-M1", custB, order: w.Order1)));
        Assert.Contains("Projekt dotyczy innego klienta niż faktura.", await Refused(Form(w, "FV-M2", w.F.Cust1, projB)));
        Assert.Contains("Projekt faktury musi być projektem zamówienia.", await Refused(Form(w, "FV-M3", w.F.Cust1, order: w.Order1)));
        Assert.Contains("Projekt faktury musi być projektem zamówienia.", await Refused(Form(w, "FV-M4", custB, projB, w.Order1)));
        await using (var read = db.NewApp())
            Assert.Equal(0, await read.SalesInvoiceTables.CountAsync());

        // Spójne dane przechodzą; edycja nie może potem dołączyć zamówienia innego klienta.
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Create(Form(w, "FV-OK", custB, projB)));
        SalesInvoiceTable saved;
        await using (var read = db.NewApp())
            saved = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-OK");
        await using (var app = db.NewApp())
        {
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(saved.RecId, saved.Version, Form(w, "FV-OK", custB, w.F.Proj1, w.Order1)));
            Assert.Contains(controller.ModelState[nameof(SalesInvoiceTable.SalesOrderId)]!.Errors, e => e.ErrorMessage.Contains("innego klienta"));
        }
        await using (var read = db.NewApp())
            Assert.Null((await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == saved.RecId)).SalesOrderId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task New_invoice_for_an_order_without_project_is_refused_and_existing_ones_stay_unchanged(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);
        var noProject = await db.AddOrderAsync("DEV1", "SO-NP", w.F.Cust1, null, w.Employee);

        // Formularz: nowa faktura do zamówienia bez projektu - czytelna odmowa, nic nie zapisane.
        await using (var app = db.NewApp())
        {
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Create(Form(w, "FV-NP1", w.F.Cust1, order: noProject)));
            Assert.Contains(controller.ModelState[nameof(SalesInvoiceTable.SalesOrderId)]!.Errors, e => e.ErrorMessage == InvoiceSourceIntegrity.OrderWithoutProjectMessage);
        }
        // Serwis tworzenia z zamówienia: odmowa przed nadaniem numeru.
        await using (var app = db.NewApp())
        {
            var result = await new SalesInvoiceService(app, Microsoft.Extensions.Logging.Abstractions.NullLogger<SalesInvoiceService>.Instance, new NumberSequenceService(app))
                .CreateInvoiceFromSalesOrderAsync(noProject, w.Employee, "DEV1");
            Assert.False(result.IsSuccess);
            Assert.Equal(InvoiceSourceIntegrity.OrderWithoutProjectMessage, result.ErrorMessage);
        }
        // Edycja nie może podpiąć istniejącej faktury do zamówienia bez projektu.
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Create(Form(w, "FV-FREE", w.F.Cust1)));
        SalesInvoiceTable free;
        await using (var read = db.NewApp())
            free = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-FREE");
        await using (var app = db.NewApp())
        {
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(free.RecId, free.Version, Form(w, "FV-FREE", w.F.Cust1, order: noProject)));
            Assert.Contains(controller.ModelState[nameof(SalesInvoiceTable.SalesOrderId)]!.Errors, e => e.ErrorMessage == InvoiceSourceIntegrity.OrderWithoutProjectMessage);
        }
        await using (var read = db.NewApp())
        {
            Assert.Null((await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == free.RecId)).SalesOrderId);
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.InvoiceId == "FV-NP1"));
        }

        // Istniejąca faktura do zamówienia bez projektu zostaje bez automatycznych zmian i można ją edytować bez zmiany zamówienia.
        var legacy = await AddLegacyInvoiceAsync(db, "DEV1", "FV-OLD", w.F.Cust1, w.Employee, noProject);
        SalesInvoiceTable old;
        await using (var read = db.NewApp())
            old = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == legacy);
        await using (var app = db.NewApp())
        {
            var form = Form(w, "FV-OLD", w.F.Cust1, order: noProject);
            form.Notes = "uwaga do starej faktury";
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Edit(legacy, old.Version, form));
        }
        await using (var read = db.NewApp())
        {
            var kept = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == legacy);
            Assert.Equal((noProject, (long?)null, "uwaga do starej faktury"), (kept.SalesOrderId!.Value, kept.ProjectId, kept.Notes));
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Upgrade_fills_line_orders_and_stops_on_sources_outside_the_header_order(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;

        // Dane w kształcie sprzed migracji: pozycje faktury ze źródłem w pozycjach zamówienia.
        var item = await db.ItemAsync();
        var order3 = await db.AddOrderAsync("DEV1", "SO-3", w.F.Cust1, w.F.Proj1, w.Employee);
        var line1 = await AddOrderLineAsync(db, w.Order1, item, 1);
        var line3 = await AddOrderLineAsync(db, order3, item, 1);
        var quotation2 = await db.AddQuotationAsync("DEV2", "Q-2", w.F.Cust2, null);
        var invoice = await AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);
        var (lineType, lineStatus, unit) = await InvoiceLineFixturesAsync(db);
        long first, second;
        await using (var app = db.NewApp())
        {
            SalesInvoiceLine Line(int no) => new()
            {
                DataAreaId = "DEV1", InvoiceId = invoice, LineNumber = no, LineTypeId = lineType, LineStatusId = lineStatus, UnitId = unit,
                Description = "Pozycja", Quantity = 1, UnitPrice = 1, NetAmount = 1, GrossAmount = 1, CurrencyId = db.Currency,
                SalesOrderId = w.Order1, SalesOrderLineId = line1, CreatedBy = w.Employee, CreatedDateTime = DateTime.UtcNow
            };
            var (a, b) = (Line(1), Line(2));
            app.SalesInvoiceLines.AddRange(a, b);
            await app.SaveChangesAsync();
            (first, second) = (a.RecId, b.RecId);
        }
        const string previous = "20261218160239_InvoicesPerCompany";
        await using (var app = db.NewApp())
            await app.GetService<IMigrator>().MigrateAsync(previous);

        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        async Task Exec(string text) => await new NpgsqlCommand(text, sql).ExecuteNonQueryAsync();
        // Niezgodne dane, których migracja nie może poprawić sama: źródło z innego zamówienia i oferta obcej spółki.
        await Exec($"""UPDATE erp."SalesInvoiceLine" SET "SalesOrderLineId" = {line3} WHERE "RecId" = {second}""");
        await Exec($"""UPDATE erp."SalesInvoiceTable" SET "SalesQuotationId" = {quotation2} WHERE "RecId" = {invoice}""");

        await using (var app = db.NewApp())
        {
            var error = await Assert.ThrowsAnyAsync<Exception>(() => app.Database.MigrateAsync());
            var pg = Assert.IsType<PostgresException>(error);
            Assert.Equal("P0001", pg.SqlState);
            Assert.Equal("Pozycje faktur ze zrodlem w innym zamowieniu niz zamowienie naglowka: 1; faktury z oferta spoza spolki lub nieistniejaca: 1. "
                         + "Popraw te dane przed migracja InvoiceLineSourceAndDraftForm.", pg.MessageText);
        }
        // Odrzucona migracja nie jest zastosowana; stan zatrzymuje się na migracji tuż przed nią (inne gałęzie mogą
        // dodać niezależne migracje między „previous” a odrzuconą).
        await using (var app = db.NewApp())
        {
            // Migracje z innych gałęzi mogą leżeć między "previous" a odrzuconą: odrzucona i dalsze nie są zastosowane.
            const string rejected = "20261218201718_InvoiceLineSourceAndDraftForm";
            var all = app.Database.GetMigrations().ToList();
            var applied = (await app.Database.GetAppliedMigrationsAsync()).ToList();
            Assert.DoesNotContain(rejected, applied);
            Assert.Contains(previous, applied);
            Assert.Equal(all[all.IndexOf(rejected) - 1], applied.Last());
        }

        // Po poprawie danych migracja przechodzi i uzupełnia zamówienie pozycji z jej pozycji zamówienia.
        await Exec($"""UPDATE erp."SalesInvoiceLine" SET "SalesOrderLineId" = {line1} WHERE "RecId" = {second}""");
        await Exec($"""UPDATE erp."SalesInvoiceTable" SET "SalesQuotationId" = NULL WHERE "RecId" = {invoice}""");
        await using (var app = db.NewApp())
        {
            await app.Database.MigrateAsync();
            Assert.Empty(await app.Database.GetPendingMigrationsAsync());
        }
        await using (var read = db.NewApp())
            Assert.Equal(new long?[] { w.Order1, w.Order1 }, await read.SalesInvoiceLines.AsNoTracking()
                .Where(l => l.RecId == first || l.RecId == second).OrderBy(l => l.RecId).Select(l => l.SalesOrderId).ToArrayAsync());
    }

    private static async Task<string> RejectedAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, Func<AppDbContext, Task> change)
    {
        await using var app = db.NewApp();
        await change(app);
        return await ConstraintAsync(() => app.SaveChangesAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_keeps_invoice_customer_project_and_order_consistent_after_source_changes(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        var custB = await db.AddCustomerAsync("DEV1", "C1B");
        var projB = await db.AddProjectAsync("DEV1", "P-CB", custB);
        await using (var seed = db.NewApp())
        {
            (await seed.ProjTables.SingleAsync(p => p.RecId == w.F.Proj1)).CustId = w.F.Cust1;
            await seed.SaveChangesAsync();
        }
        await AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);

        // Zmiana źródeł wskazywanych przez fakturę: klient zamówienia, projekt zamówienia, klient projektu.
        Assert.Equal(InvoiceSourceIntegrity.OrderCustomerConstraint,
            await RejectedAsync(db, async a => (await a.SalesOrders.SingleAsync(o => o.RecId == w.Order1)).CustId = custB));
        Assert.Equal(InvoiceSourceIntegrity.OrderProjectConstraint,
            await RejectedAsync(db, async a => (await a.SalesOrders.SingleAsync(o => o.RecId == w.Order1)).ProjId = projB));
        Assert.Equal(InvoiceSourceIntegrity.OrderProjectConstraint,
            await RejectedAsync(db, async a => (await a.SalesOrders.SingleAsync(o => o.RecId == w.Order1)).ProjId = null));
        Assert.Equal(InvoiceSourceIntegrity.ProjectCustomerCheck,
            await RejectedAsync(db, async a => (await a.ProjTables.SingleAsync(p => p.RecId == w.F.Proj1)).CustId = custB));

        // Zapis faktury z pominięciem aplikacji: zamówienie innego klienta, zamówienie z projektem a faktura bez,
        // zamówienie bez projektu a faktura z projektem, projekt innego klienta.
        var order4 = await db.AddOrderAsync("DEV1", "SO-4", w.F.Cust1, null, w.Employee);
        Assert.Equal(InvoiceSourceIntegrity.OrderCustomerConstraint, await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", custB, w.Employee, projB, w.Order1)));
        Assert.Equal(InvoiceSourceIntegrity.OrderProjectCheck, await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust1, w.Employee, null, w.Order1)));
        Assert.Equal(InvoiceSourceIntegrity.OrderProjectConstraint, await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust1, w.Employee, w.F.Proj1, order4)));
        Assert.Equal(InvoiceSourceIntegrity.ProjectCustomerCheck, await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust1, w.Employee, projB)));

        // Nowej faktury do zamówienia bez projektu baza nie przyjmie (decyzja po #183), także z pominięciem aplikacji.
        Assert.Equal(InvoiceSourceIntegrity.OrderRequiresProjectCheck, await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-3", w.F.Cust1, w.Employee, null, order4)));

        // Faktura sprzed tej reguły (zamówienie bez projektu) zostaje zgodna, ale nadanie projektu zamówieniu rozspójniłoby
        // ją; projekt bez klienta nie ogranicza faktury, a późniejsze przypisanie mu klienta - tak.
        var legacy = await AddLegacyInvoiceAsync(db, "DEV1", "FV-3", w.F.Cust1, w.Employee, order4);
        Assert.Equal(InvoiceSourceIntegrity.OrderProjectCheck,
            await RejectedAsync(db, async a => (await a.SalesOrders.SingleAsync(o => o.RecId == order4)).ProjId = w.F.Proj1));
        var free = await db.AddProjectAsync("DEV1", "P-FREE", null);
        await AddInvoiceAsync(db, "DEV1", "FV-4", custB, w.Employee, free);
        Assert.Equal(InvoiceSourceIntegrity.ProjectCustomerCheck,
            await RejectedAsync(db, async a => (await a.ProjTables.SingleAsync(p => p.RecId == free)).CustId = w.F.Cust1));
        await using (var app = db.NewApp())
        {
            (await app.ProjTables.SingleAsync(p => p.RecId == free)).CustId = custB; // zgodny klient: dozwolone
            await app.SaveChangesAsync();
        }
        // Istniejącą fakturę bez projektu można dalej edytować bez zmiany zamówienia; ponowne podpięcie zamówienia bez projektu - nie.
        await using (var app = db.NewApp())
        {
            (await app.SalesInvoiceTables.SingleAsync(i => i.RecId == legacy)).Notes = "edycja bez zmiany źródła";
            await app.SaveChangesAsync();
        }
        Assert.Equal(InvoiceSourceIntegrity.OrderRequiresProjectCheck, await RejectedAsync(db, async a =>
        {
            var inv = await a.SalesInvoiceTables.SingleAsync(i => i.RecId == legacy);
            inv.SalesOrderId = null;
            await a.SaveChangesAsync();
            inv.SalesOrderId = order4;
        }));
        // Zmiana niezwiązana z fakturą (opis zamówienia) przechodzi.
        await using (var app = db.NewApp())
        {
            (await app.SalesOrders.SingleAsync(o => o.RecId == w.Order1)).Description = "bez zmian źródeł";
            await app.SaveChangesAsync();
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Confirmation_and_revert_cannot_break_an_existing_invoice(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await PostgreSqlOrderConfirmationTests.SetupAsync(db);
        var actor = new OrderActor(c.Employee, "editor");

        // Potwierdzenie nadaje projekt zamówieniu, które ma fakturę sprzed reguły (bez projektu): odmowa z listą faktur
        // i sposobem rozwiązania; faktura i zamówienie bez automatycznych zmian.
        var draft = await PostgreSqlOrderConfirmationTests.OrderAsync(c, "SO-C1");
        var legacy = await AddLegacyInvoiceAsync(db, "DEV1", "FV-C1", c.F.Cust1, c.Employee, draft);
        await using (var app = db.NewApp())
        {
            var result = await PostgreSqlOrderConfirmationTests.Service(app).ConfirmAsync(
                PostgreSqlOrderConfirmationTests.Cmd(c, draft, await PostgreSqlOrderConfirmationTests.VersionAsync(c, draft)));
            Assert.Equal(ConfirmOutcome.Invalid, result.Outcome);
            var error = Assert.Single(result.Errors, e => e.Contains("faktury robocze"));
            Assert.Contains("(FV-C1)", error);
            Assert.Contains("usuń te faktury robocze albo odłącz je od zamówienia", error);
        }
        await using (var read = db.NewApp())
        {
            Assert.Null((await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == draft)).ProjId);
            Assert.Equal(0, await read.SalesOrderConfirmations.CountAsync(x => x.SalesOrderRecId == draft));
            var kept = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == legacy);
            Assert.Equal((draft, (long?)null), (kept.SalesOrderId!.Value, kept.ProjectId));
        }
        // Ręczne rozwiązanie (usunięcie faktury roboczej) odblokowuje potwierdzenie.
        await using (var app = db.NewApp())
        {
            app.SalesInvoiceTables.Remove(await app.SalesInvoiceTables.SingleAsync(i => i.RecId == legacy));
            await app.SaveChangesAsync();
        }
        await using (var app = db.NewApp())
            Assert.Equal(ConfirmOutcome.Confirmed, (await PostgreSqlOrderConfirmationTests.Service(app).ConfirmAsync(
                PostgreSqlOrderConfirmationTests.Cmd(c, draft, await PostgreSqlOrderConfirmationTests.VersionAsync(c, draft)))).Outcome);

        // Przywrócenie potwierdzonych warunków nie może zmienić projektu, którego używa faktura utworzona w trakcie zmiany.
        var order = await PostgreSqlOrderConfirmationTests.OrderAsync(c, "SO-C2");
        long confirmedProject;
        await using (var app = db.NewApp())
        {
            var result = await PostgreSqlOrderConfirmationTests.Service(app).ConfirmAsync(
                PostgreSqlOrderConfirmationTests.Cmd(c, order, await PostgreSqlOrderConfirmationTests.VersionAsync(c, order)));
            Assert.Equal(ConfirmOutcome.Confirmed, result.Outcome);
            confirmedProject = result.ProjectId!.Value;
        }
        await using (var app = db.NewApp())
            Assert.True((await new SalesOrderRevisionService(app).ReopenAsync("DEV1", order, await PostgreSqlOrderConfirmationTests.VersionAsync(c, order), "zmiana", actor)).Success);
        var other = await db.AddProjectAsync("DEV1", "P-OTHER", c.F.Cust1);
        await using (var app = db.NewApp())
        {
            (await app.SalesOrders.SingleAsync(o => o.RecId == order)).ProjId = other;
            await app.SaveChangesAsync();
        }
        await AddInvoiceAsync(db, "DEV1", "FV-C2", c.F.Cust1, c.Employee, other, order);
        await using (var app = db.NewApp())
        {
            var reverted = await new SalesOrderRevisionService(app).RevertRevisionAsync("DEV1", order, await PostgreSqlOrderConfirmationTests.VersionAsync(c, order), "wracamy", actor);
            Assert.Equal(OrderActionOutcome.Invalid, reverted.Outcome);
        }
        await using (var read = db.NewApp())
            Assert.Equal(other, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).ProjId);
        Assert.NotEqual(confirmedProject, other);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_source_change_and_invoice_save_serialize_and_keep_consistency(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);
        var custB = await db.AddCustomerAsync("DEV1", "C1B");

        await using var other = new NpgsqlConnection(db.ConnectionString);
        await other.OpenAsync();
        async Task Exec(NpgsqlTransaction tx, string sql) => await new NpgsqlCommand(sql, other, tx).ExecuteNonQueryAsync();

        // 1. Zmiana klienta projektu (niezatwierdzona) wyprzedza zapis faktury, który przeszedł walidację na starych danych:
        //    zapis czeka na blokadę projektu, po zatwierdzeniu zmiany widzi nowego klienta i wraca z komunikatem.
        await using (var tx = await other.BeginTransactionAsync())
        {
            await Exec(tx, $"""UPDATE erp."ProjTable" SET "CustId" = {custB} WHERE "RecId" = {w.F.Proj1}""");
            Task<IActionResult> create;
            var app = db.NewApp();
            await using (app)
            {
                var controller = In(w, app, "DEV1");
                create = controller.Create(Form(w, "FV-P1", w.F.Cust1, w.F.Proj1));
                await Task.Delay(700);
                Assert.False(create.IsCompleted, "Zapis faktury nie czekał na blokadę projektu.");
                await tx.CommitAsync();
                Assert.IsType<ViewResult>(await create);
                Assert.Contains(controller.ModelState[string.Empty]!.Errors, e => e.ErrorMessage == InvoiceSourceIntegrity.ChangedSourceMessage);
            }
        }
        await using (var read = db.NewApp())
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.InvoiceId == "FV-P1"));

        // 2. Niezatwierdzona faktura wyprzedza zmianę źródła: zmiana czeka na blokadę, a po zatwierdzeniu faktury baza ją odrzuca.
        var order5 = await db.AddOrderAsync("DEV1", "SO-5", custB, w.F.Proj1, w.Employee);
        async Task<string> ChangeWhileInvoiceIsOpen(string number, long cust, long? project, long? order, Func<AppDbContext, Task> change)
        {
            await using var tx = await other.BeginTransactionAsync();
            await Exec(tx, $"""
                INSERT INTO erp."SalesInvoiceTable" ("DataAreaId", "InvoiceId", "InvoiceDate", "DueDate", "CurrencyCode", "CustId", "ProjectId",
                    "SalesOrderId", "NetAmount", "TaxAmount", "GrossAmount", "CreatedBy")
                VALUES ('DEV1', '{number}', DATE '2026-12-18', DATE '2027-01-18', {db.Currency}, {cust}, {project?.ToString() ?? "NULL"},
                    {order?.ToString() ?? "NULL"}, 0, 0, 0, {w.Employee})
                """);
            var pending = RejectedAsync(db, change);
            await Task.Delay(700);
            Assert.False(pending.IsCompleted, $"Zmiana źródła faktury {number} nie czekała na transakcję faktury.");
            await tx.CommitAsync();
            return await pending;
        }
        Assert.Equal(InvoiceSourceIntegrity.ProjectCustomerCheck, await ChangeWhileInvoiceIsOpen("FV-P2", custB, w.F.Proj1, null,
            async a => (await a.ProjTables.SingleAsync(p => p.RecId == w.F.Proj1)).CustId = w.F.Cust1));
        Assert.Equal(InvoiceSourceIntegrity.OrderCustomerConstraint, await ChangeWhileInvoiceIsOpen("FV-P3", custB, w.F.Proj1, order5,
            async a => (await a.SalesOrders.SingleAsync(o => o.RecId == order5)).CustId = w.F.Cust1));
        Assert.Equal(InvoiceSourceIntegrity.OrderProjectConstraint, await ChangeWhileInvoiceIsOpen("FV-P4", custB, w.F.Proj1, order5,
            async a => (await a.SalesOrders.SingleAsync(o => o.RecId == order5)).ProjId = null));
        await using (var read = db.NewApp())
        {
            var o5 = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order5);
            Assert.Equal((custB, (long?)w.F.Proj1), (o5.CustId!.Value, o5.ProjId));
        }
        await using (var read = db.NewApp())
            Assert.Equal(custB, (await read.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == w.F.Proj1)).CustId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Upgrade_stops_on_invoices_inconsistent_with_their_order_or_project(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        var custB = await db.AddCustomerAsync("DEV1", "C1B");
        var projB = await db.AddProjectAsync("DEV1", "P-CB", custB);
        var invoice = await AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);
        var loose = await AddInvoiceAsync(db, "DEV1", "FV-2", custB, w.Employee, projB);
        const string previous = "20261218201718_InvoiceLineSourceAndDraftForm";
        await using (var app = db.NewApp())
            await app.GetService<IMigrator>().MigrateAsync(previous);

        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        async Task Exec(string text) => await new NpgsqlCommand(text, sql).ExecuteNonQueryAsync();
        // Dane sprzed reguły: klient i projekt niezgodne z zamówieniem oraz projekt innego klienta.
        await Exec($"""UPDATE erp."SalesInvoiceTable" SET "CustId" = {custB}, "ProjectId" = NULL WHERE "RecId" = {invoice}""");
        await Exec($"""UPDATE erp."SalesInvoiceTable" SET "CustId" = {w.F.Cust1} WHERE "RecId" = {loose}""");

        await using (var app = db.NewApp())
        {
            var pg = Assert.IsType<PostgresException>(await Assert.ThrowsAnyAsync<Exception>(() => app.Database.MigrateAsync()));
            Assert.Equal("P0001", pg.SqlState);
            Assert.Equal("Faktury z klientem innym niz klient zamowienia: 1; z projektem innym niz projekt zamowienia: 1; z projektem innego klienta: 1. "
                         + "Popraw te dane przed migracja InvoiceSourceConsistency.", pg.MessageText);
        }
        // Odrzucona migracja nie jest zastosowana; stan zatrzymuje się na migracji tuż przed nią (inne gałęzie mogą
        // dodać niezależne migracje między „previous” a odrzuconą).
        await using (var app = db.NewApp())
        {
            const string rejected = "20261218212905_InvoiceSourceConsistency";
            var all = app.Database.GetMigrations().ToList();
            var applied = (await app.Database.GetAppliedMigrationsAsync()).ToList();
            Assert.DoesNotContain(rejected, applied);
            Assert.Contains(previous, applied);
            Assert.Equal(all[all.IndexOf(rejected) - 1], applied.Last());
        }

        // Migracja niczego nie poprawiła sama; po ręcznej poprawie przechodzi.
        await Exec($"""UPDATE erp."SalesInvoiceTable" SET "CustId" = {w.F.Cust1}, "ProjectId" = {w.F.Proj1} WHERE "RecId" = {invoice}""");
        await Exec($"""UPDATE erp."SalesInvoiceTable" SET "CustId" = {custB} WHERE "RecId" = {loose}""");
        await using (var app = db.NewApp())
        {
            await app.Database.MigrateAsync();
            Assert.Empty(await app.Database.GetPendingMigrationsAsync());
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Upgrade_keeps_existing_invoices_of_orders_without_project_and_confirmation_waits_for_manual_resolution(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await PostgreSqlOrderConfirmationTests.SetupAsync(db);
        var draft = await PostgreSqlOrderConfirmationTests.OrderAsync(c, "SO-U1");

        // Baza w stanie sprzed reguły (cofnięcie do poprzedniej migracji uruchamia też Down nowej) z fakturą do zamówienia
        // bez projektu, utworzoną zwykłym zapisem, jak przed wdrożeniem.
        const string rule = "20261218221227_InvoiceRequiresOrderProject";
        await using (var app = db.NewApp())
        {
            var all = app.Database.GetMigrations().ToList();
            await app.GetService<IMigrator>().MigrateAsync(all[all.IndexOf(rule) - 1]);
            Assert.DoesNotContain(rule, await app.Database.GetAppliedMigrationsAsync());
        }
        var legacy = await AddInvoiceAsync(db, "DEV1", "FV-U1", c.F.Cust1, c.Employee, null, draft);
        SalesInvoiceTable before;
        await using (var read = db.NewApp())
            before = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == legacy);

        // Aktualizacja przechodzi na takich danych i niczego w nich nie zmienia.
        await using (var app = db.NewApp())
        {
            await app.Database.MigrateAsync();
            Assert.Empty(await app.Database.GetPendingMigrationsAsync());
        }
        await using (var read = db.NewApp())
        {
            var after = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == legacy);
            Assert.Equal((before.SalesOrderId, before.ProjectId, before.CustId, before.Version), (after.SalesOrderId, after.ProjectId, after.CustId, after.Version));
        }

        // Po aktualizacji: nowa faktura do tego zamówienia jest odrzucana przez bazę, istniejącą można edytować bez zmiany zamówienia.
        Assert.Equal(InvoiceSourceIntegrity.OrderRequiresProjectCheck, await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-U2", c.F.Cust1, c.Employee, null, draft)));
        await using (var app = db.NewApp())
        {
            (await app.SalesInvoiceTables.SingleAsync(i => i.RecId == legacy)).Notes = "po aktualizacji";
            await app.SaveChangesAsync();
        }

        // Potwierdzenie czeka na ręczne rozwiązanie: odmowa z numerem faktury, nic nie zmienione.
        await using (var app = db.NewApp())
        {
            var result = await PostgreSqlOrderConfirmationTests.Service(app).ConfirmAsync(
                PostgreSqlOrderConfirmationTests.Cmd(c, draft, await PostgreSqlOrderConfirmationTests.VersionAsync(c, draft)));
            Assert.Equal(ConfirmOutcome.Invalid, result.Outcome);
            Assert.Contains(result.Errors, e => e.Contains("(FV-U1)") && e.Contains("usuń te faktury robocze"));
        }
        await using (var read = db.NewApp())
        {
            Assert.Null((await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == draft)).ProjId);
            var kept = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == legacy);
            Assert.Equal((draft, (long?)null, "po aktualizacji"), (kept.SalesOrderId!.Value, kept.ProjectId, kept.Notes));
        }

        // Po usunięciu faktury roboczej potwierdzenie przechodzi i nadaje projekt.
        await using (var app = db.NewApp())
        {
            app.SalesInvoiceTables.Remove(await app.SalesInvoiceTables.SingleAsync(i => i.RecId == legacy));
            await app.SaveChangesAsync();
        }
        await using (var app = db.NewApp())
        {
            var result = await PostgreSqlOrderConfirmationTests.Service(app).ConfirmAsync(
                PostgreSqlOrderConfirmationTests.Cmd(c, draft, await PostgreSqlOrderConfirmationTests.VersionAsync(c, draft)));
            Assert.Equal(ConfirmOutcome.Confirmed, result.Outcome);
        }
        await using (var read = db.NewApp())
            Assert.NotNull((await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == draft)).ProjId);
    }

    /// <summary>Przed zapisem formularza inna sesja zapisuje fakturę o tym samym numerze (jak równoległe żądanie).</summary>
    private sealed class ConcurrentNumber(Func<Task> competitor) : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        private bool _done;

        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_done) { _done = true; await competitor(); }
            return result;
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Concurrent_number_collision_returns_the_form_with_a_message(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);

        // Create: obie sesje przeszły walidację; drugi zapis dostaje unikalny indeks i wraca formularz z danymi.
        var race = new ConcurrentNumber(() => AddInvoiceAsync(db, "DEV1", "FV-R", w.F.Cust1, w.Employee));
        var form = Form(w, "FV-R", w.F.Cust1);
        form.Notes = "moje dane";
        await using (var app = db.NewApp(interceptor: race))
        {
            var controller = In(w, app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Create(form));
            Assert.Equal("moje dane", Assert.IsType<SalesInvoiceTable>(view.Model).Notes);
            Assert.Contains(controller.ModelState[nameof(SalesInvoiceTable.InvoiceId)]!.Errors, e => e.ErrorMessage.Contains("już istnieje"));
        }
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesInvoiceTables.CountAsync(i => i.InvoiceId == "FV-R"));

        // Edit: zmiana numeru na zajęty w międzyczasie także kończy się komunikatem, bez zapisu.
        var own = await AddInvoiceAsync(db, "DEV1", "FV-E", w.F.Cust1, w.Employee);
        uint version;
        await using (var read = db.NewApp())
            version = (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == own)).Version;
        var edit = new ConcurrentNumber(() => AddInvoiceAsync(db, "DEV1", "FV-E2", w.F.Cust1, w.Employee));
        await using (var app = db.NewApp(interceptor: edit))
        {
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(own, version, Form(w, "FV-E2", w.F.Cust1)));
            Assert.Contains(controller.ModelState[nameof(SalesInvoiceTable.InvoiceId)]!.Errors, e => e.ErrorMessage.Contains("już istnieje"));
        }
        await using (var read = db.NewApp())
            Assert.Equal("FV-E", (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == own)).InvoiceId);
    }

    private static SalesInvoiceTablesController In(World w, AppDbContext app, string company)
        => new(app, new FixedCompanyContext(company), w.User);

    private static SalesInvoiceTable Form(World w, string number, long cust, long? project = null, long? order = null) => new()
    {
        InvoiceId = number, InvoiceDate = new DateOnly(2026, 12, 18), DueDate = new DateOnly(2027, 1, 18),
        CurrencyCode = w.Db.Currency, CustId = cust, ProjectId = project, SalesOrderId = order
    };

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_works_only_inside_its_company_and_ignores_server_fields(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);

        var foreign = await AddInvoiceAsync(db, "DEV2", "FV-X", w.F.Cust2, w.Employee);

        // Odczyt cudzej faktury: 404 w każdej akcji; lista pokazuje tylko własne.
        await using (var app = db.NewApp())
        {
            var c = In(w, app, "DEV1");
            Assert.IsType<NotFoundResult>(await c.Details(foreign));
            Assert.IsType<NotFoundResult>(await c.Edit(foreign));
            Assert.IsType<NotFoundResult>(await c.Delete(foreign));
            Assert.IsType<NotFoundResult>(await c.Edit(foreign, 0, Form(w, "FV-Y", w.F.Cust1)));
            Assert.IsType<NotFoundResult>(await c.DeleteConfirmed(foreign, 0));
            var list = Assert.IsAssignableFrom<IEnumerable<SalesInvoiceTable>>(Assert.IsType<ViewResult>(await c.Index(null)).Model);
            Assert.Empty(list);
        }

        // Obce referencje w formularzu: błąd walidacji, brak zapisu.
        foreach (var bad in new[] { Form(w, "FV-1", w.F.Cust2), Form(w, "FV-1", w.F.Cust1, order: w.Order2) })
        {
            await using var app = db.NewApp();
            Assert.IsType<ViewResult>(await In(w, app, "DEV1").Create(bad));
        }
        await using (var app = db.NewApp())
            Assert.Equal(1, await app.SalesInvoiceTables.CountAsync());

        // Poprawny zapis: spółka, autor i data z serwera, mimo wartości podanych w formularzu.
        var spoofed = Form(w, "FV-1", w.F.Cust1, w.F.Proj1, w.Order1);
        spoofed.DataAreaId = "DEV2"; spoofed.IsPosted = true; spoofed.IsExported = true; spoofed.CreatedBy = 999999;
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Create(spoofed));
        SalesInvoiceTable saved;
        await using (var app = db.NewApp())
            saved = await app.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-1" && i.DataAreaId == "DEV1");
        Assert.Equal(w.Employee, saved.CreatedBy);
        Assert.NotEqual(true, saved.IsPosted);
        Assert.NotEqual(true, saved.IsExported);

        // Duplikat numeru w spółce jest odrzucony, ten sam numer w drugiej spółce przechodzi.
        await using (var app = db.NewApp())
            Assert.IsType<ViewResult>(await In(w, app, "DEV1").Create(Form(w, "FV-1", w.F.Cust1)));
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV2").Create(Form(w, "FV-1", w.F.Cust2)));

        // Wersja: nieaktualny token to konflikt bez zapisu, aktualny przechodzi, a usunięcie ze starym tokenem to 409.
        var form = Form(w, "FV-1", w.F.Cust1, w.F.Proj1, w.Order1);
        form.Notes = "zmiana A";
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Edit(saved.RecId, saved.Version, form));
        var stale = Form(w, "FV-1", w.F.Cust1, w.F.Proj1, w.Order1);
        stale.Notes = "zmiana B (stara strona)";
        await using (var app = db.NewApp())
        {
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(saved.RecId, saved.Version, stale));
            Assert.Contains(controller.ModelState[string.Empty]!.Errors, e => e.ErrorMessage.Contains("zmieniona przez inną osobę"));
        }
        await using (var read = db.NewApp())
            Assert.Equal("zmiana A", (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == saved.RecId)).Notes);
        await using (var app = db.NewApp())
            Assert.IsType<ConflictObjectResult>(await In(w, app, "DEV1").DeleteConfirmed(saved.RecId, saved.Version));
        uint current;
        await using (var read = db.NewApp())
            current = (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == saved.RecId)).Version;
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").DeleteConfirmed(saved.RecId, current));
        await using (var read = db.NewApp())
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.RecId == saved.RecId));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Service_creates_the_invoice_in_the_company_of_the_order_and_refuses_a_foreign_order(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        await using (var seed = w.Db.NewApp())
            foreach (var company in new[] { "DEV1", "DEV2" })
                seed.NumberSequences.Add(new NumberSequence { DataAreaId = company, Code = SalesInvoiceService.NumberSequenceCode,
                    Format = "SI-{####}", NextNumber = 1, ResetAnnually = false, LastReset = DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow });
        await using (var seed = w.Db.NewApp()) await seed.SaveChangesAsync();

        async Task<ServiceResult<SalesInvoiceTable>> Create(long order, string company)
        {
            await using var app = w.Db.NewApp();
            return await new SalesInvoiceService(app, Microsoft.Extensions.Logging.Abstractions.NullLogger<SalesInvoiceService>.Instance, new NumberSequenceService(app))
                .CreateInvoiceFromSalesOrderAsync(order, w.Employee, company);
        }

        // Zamówienie spółki DEV2 nie jest dostępne ze spółki DEV1.
        Assert.False((await Create(w.Order2, "DEV1")).IsSuccess);
        await using (var read = w.Db.NewApp())
            Assert.Equal(0, await read.SalesInvoiceTables.CountAsync());
    }

    private static void UseNpgsql<TContext>(IServiceCollection services, string connection, string schema) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseNpgsql(connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    /// <summary>Pole formularza wysyłanego na daną akcję (jak przeglądarka: tylko pola tego formularza).</summary>
    private static string FormField(string html, string action, string name)
    {
        var form = Regex.Match(html, $"<form[^>]*action=\"{Regex.Escape(action)}\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
        Assert.True(form.Success, $"Brak formularza {action}.");
        var m = Regex.Match(form.Groups[1].Value, $"name=\"{name}\"[^>]*value=\"([^\"]*)\"|value=\"([^\"]*)\"[^>]*name=\"{name}\"");
        Assert.True(m.Success, $"Formularz {action} nie ma pola {name}.");
        return WebUtility.HtmlDecode(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_create_edit_conflict_and_delete_keep_the_selected_company(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        string email;
        long dev1;
        await using (var read = w.Db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == w.Employee)).Email!;
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
        }
        var userName = email.Split('@')[0]; // konto łączy się z pracownikiem po adresie e-mail
        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, w.Db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, w.Db.ConnectionString, "erp");
        });
        var accountId = await factory.SeedUserAsync(userName, "Tests-Passw0rd!", "Sprzedaż");
        await factory.SetMembershipAsync(accountId, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, userName, "Tests-Passw0rd!")).StatusCode);
        var select = await client.GetStringAsync("/Company/Select");
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["company"] = "DEV1", ["returnUrl"] = "/", ["__RequestVerificationToken"] = FormToken(select) }))).StatusCode);

        var foreign = await AddInvoiceAsync(w.Db, "DEV2", "FV-X", w.F.Cust2, w.Employee);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/SalesInvoiceTables/Details/{foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/SalesInvoiceTables/Edit/{foreign}")).StatusCode);

        // Create: formularz bez spółki w danych, spółka z kontekstu (pole __Company), numer unikalny w spółce.
        var createPage = await client.GetStringAsync("/SalesInvoiceTables/Create");
        Dictionary<string, string> Body(string page, string action, string notes) => new()
        {
            ["InvoiceId"] = "FV-HTTP", ["InvoiceDate"] = "2026-12-18", ["DueDate"] = "2027-01-18", ["CurrencyCode"] = w.Db.Currency.ToString(),
            ["CustId"] = w.F.Cust1.ToString(), ["Notes"] = notes,
            ["__RequestVerificationToken"] = FormToken(page), ["__Company"] = FormField(page, action, "__Company")
        };
        // Podrobione pola stanu, kwot i referencji bez obsługi (np. dopisane w narzędziach przeglądarki) są ignorowane.
        Assert.DoesNotContain("name=\"InvoiceStatus\"", createPage);
        Assert.DoesNotContain("name=\"PaidAmount\"", createPage);
        var forged = Body(createPage, "/SalesInvoiceTables/Create", "start");
        forged["InvoiceStatus"] = "3"; forged["PaymentStatus"] = "3"; forged["ApprovalStatus"] = "2"; forged["TaxCompliance"] = "2";
        forged["NetAmount"] = "500"; forged["GrossAmount"] = "615"; forged["PaidAmount"] = "615"; forged["PostingDate"] = "2026-12-01";
        forged["IsElectronic"] = "true"; forged["SalesQuotationId"] = "987654321";
        var created = await client.PostAsync("/SalesInvoiceTables/Create", new FormUrlEncodedContent(forged));
        Assert.True(created.StatusCode == HttpStatusCode.Redirect, "Create: " + created.StatusCode + " " + string.Join(" | ", Regex.Matches(await created.Content.ReadAsStringAsync(), "(field-validation-error|validation-summary-errors|text-danger)[^>]*>(.*?)</(span|div|ul)>", RegexOptions.Singleline).Select(m => WebUtility.HtmlDecode(m.Groups[2].Value).Trim()).Where(t => t.Length > 0)));
        long id;
        uint version;
        await using (var read = w.Db.NewApp())
        {
            var saved = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-HTTP");
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Null(saved.InvoiceStatus); Assert.Null(saved.PaymentStatus); Assert.Null(saved.ApprovalStatus); Assert.Null(saved.TaxCompliance);
            Assert.Equal(0m, saved.NetAmount); Assert.Equal(0m, saved.GrossAmount); Assert.Equal(0m, saved.PaidAmount);
            Assert.Null(saved.PostingDate); Assert.False(saved.IsElectronic); Assert.Null(saved.SalesQuotationId);
            (id, version) = (saved.RecId, saved.Version);
        }

        // Edit: strona niesie wersję; zapis przechodzi, a ta sama (już nieaktualna) strona kończy się konfliktem bez zapisu.
        var editPage = await client.GetStringAsync($"/SalesInvoiceTables/Edit/{id}");
        Assert.Equal(version.ToString(), FormField(editPage, $"/SalesInvoiceTables/Edit/{id}", "Version"));
        Dictionary<string, string> Edit(string notes) { var b = Body(editPage, $"/SalesInvoiceTables/Edit/{id}", notes); b["Version"] = version.ToString(); b["RecId"] = id.ToString(); return b; }
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync($"/SalesInvoiceTables/Edit/{id}", new FormUrlEncodedContent(Edit("A")))).StatusCode);
        var stale = await client.PostAsync($"/SalesInvoiceTables/Edit/{id}", new FormUrlEncodedContent(Edit("B")));
        Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
        Assert.Contains("zmieniona przez inną osobę", WebUtility.HtmlDecode(await stale.Content.ReadAsStringAsync()));
        await using (var read = w.Db.NewApp())
            Assert.Equal("A", (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == id)).Notes);

        // Klient i zamówienie muszą do siebie pasować także przez HTTP: zamówienie innego klienta jest odrzucone bez zapisu.
        var custB = await w.Db.AddCustomerAsync("DEV1", "C1H");
        var mixedPage = await client.GetStringAsync("/SalesInvoiceTables/Create");
        var mixed = Body(mixedPage, "/SalesInvoiceTables/Create", "mix");
        mixed["InvoiceId"] = "FV-MIX"; mixed["CustId"] = custB.ToString(); mixed["SalesOrderId"] = w.Order1.ToString(); mixed["ProjectId"] = w.F.Proj1.ToString();
        var refused = await client.PostAsync("/SalesInvoiceTables/Create", new FormUrlEncodedContent(mixed));
        Assert.Equal(HttpStatusCode.OK, refused.StatusCode);
        Assert.Contains("Zamówienie dotyczy innego klienta niż faktura.", WebUtility.HtmlDecode(await refused.Content.ReadAsStringAsync()));
        await using (var read = w.Db.NewApp())
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.InvoiceId == "FV-MIX"));

        // Źródła istniejącej faktury przez formularze HTTP: zmiana klienta zamówienia i klienta projektu wraca z komunikatem.
        await AddInvoiceAsync(w.Db, "DEV1", "FV-HO", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);
        var orderPage = await client.GetStringAsync($"/SalesOrders/Edit/{w.Order1}?company=DEV1");
        var orderForm = PostgreSqlOrderHttpTests.FormFields(orderPage, "/SalesOrders/Edit");
        orderForm["CustId"] = custB.ToString();
        orderForm["__RequestVerificationToken"] = FormToken(orderPage);
        var orderEdit = await client.PostAsync($"/SalesOrders/Edit/{w.Order1}?company=DEV1", new FormUrlEncodedContent(orderForm));
        Assert.Equal(HttpStatusCode.OK, orderEdit.StatusCode);
        Assert.Contains("FV-HO", WebUtility.HtmlDecode(await orderEdit.Content.ReadAsStringAsync()));
        var projectPage = await client.GetStringAsync($"/ProjTables/Edit/{w.F.Proj1}");
        var projectForm = PostgreSqlOrderHttpTests.FormFields(projectPage, "/ProjTables/Edit");
        projectForm["CustId"] = custB.ToString();
        projectForm["__RequestVerificationToken"] = FormToken(projectPage);
        var projectEdit = await client.PostAsync($"/ProjTables/Edit/{w.F.Proj1}", new FormUrlEncodedContent(projectForm));
        Assert.Equal(HttpStatusCode.OK, projectEdit.StatusCode);
        Assert.Contains("FV-HO", WebUtility.HtmlDecode(await projectEdit.Content.ReadAsStringAsync()));
        await using (var read = w.Db.NewApp())
        {
            Assert.Equal(w.F.Cust1, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == w.Order1)).CustId);
            Assert.Null((await read.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == w.F.Proj1)).CustId);
        }

        // Delete: strona potwierdzenia niesie wersję; usunięcie przechodzi.
        var deletePage = await client.GetStringAsync($"/SalesInvoiceTables/Delete/{id}");
        var deleteVersion = Regex.Match(deletePage, "name=\"version\"[^>]*value=\"(\\d+)\"");
        Assert.True(deleteVersion.Success, "Brak wersji w formularzu usunięcia.");
        var removed = await client.PostAsync($"/SalesInvoiceTables/Delete/{id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["RecId"] = id.ToString(), ["version"] = deleteVersion.Groups[1].Value,
            ["__RequestVerificationToken"] = FormToken(deletePage), ["__Company"] = FormField(deletePage, $"/SalesInvoiceTables/Delete/{id}", "__Company")
        }));
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        await using (var read = w.Db.NewApp())
        {
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.RecId == id));
            Assert.True(await read.SalesInvoiceTables.AnyAsync(i => i.RecId == foreign));
        }
    }
}
