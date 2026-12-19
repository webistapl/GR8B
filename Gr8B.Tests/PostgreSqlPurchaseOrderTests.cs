using System.Net;
using Npgsql;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;
using static Gr8B.Tests.PostgreSqlOrderConfirmationTests;
using static Gr8B.Tests.PostgreSqlWorkOrderTests;

namespace Gr8B.Tests;

/// <summary>US-022 / TSK-043, TSK-044: zamówienia zakupu projektu — relacje, zapotrzebowanie, potwierdzenie i ochrona historii.</summary>
public partial class PostgreSqlPurchaseOrderTests
{
    private const string Pwd = "Tests-Passw0rd!";

    internal sealed record Setup(Ctx C, long Vendor, long Project, long SourceProject, long SourceLine);

    internal static async Task<Setup> SetupAsync2(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var c = await SetupWithNumbersAsync(db);
        await using (var app = db.NewApp())
        {
            app.NumberSequences.Add(new NumberSequence { Code = "PUR", DataAreaId = "DEV1", Format = "ZK-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
            await app.SaveChangesAsync();
        }
        long vendor;
        await using (var app = db.NewApp())
        {
            var v = new VendTable { VendAlias = "PUR", VendName = "Dostawca testowy" };
            app.VendTables.Add(v);
            await app.SaveChangesAsync();
            vendor = v.RecId;
        }
        var (project, line) = await ConfirmedOrderAsync(c, "SO-P1");
        return new Setup(c, vendor, project, project, line);
    }

    // Zamówienie sprzedaży SO-P1 ma pozycję 1 na 2 szt. po 10 z rabatem 10% (zapotrzebowanie = 2).
    internal static async Task<(long Project, long Line)> ConfirmedOrderAsync(Ctx c, string number)
    {
        var id = await OrderAsync(c, number);
        await using (var app = c.Db.NewApp())
            Assert.Equal(ConfirmOutcome.Confirmed, (await Service(app).ConfirmAsync(Cmd(c, id, await VersionAsync(c, id)))).Outcome);
        await using var read = c.Db.NewApp();
        var project = (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == id)).ProjId!.Value;
        var line = await read.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == id).OrderBy(l => l.LineNumber).Select(l => l.RecId).FirstAsync();
        return (project, line);
    }

    private static PurchaseHeaderInput Header(Setup s, long? project = null, long? vendor = null)
        => new(vendor ?? s.Vendor, project ?? s.Project, s.C.Db.Currency, Today.AddDays(14), "Zakup materiału", null);

    private static PurchaseLineInput Line(Setup s, decimal qty, long? source = null, long? lineId = null, decimal price = 5m, decimal pct = 0m, decimal amount = 0m)
        => new(lineId, s.C.Item, qty, price, pct, amount, source, null);

    private static async Task<PurchaseResult> Save(Setup s, PurchaseHeaderInput header, PurchaseLineInput[] lines, long? orderId = null, uint version = 0, Guid? key = null, string company = "DEV1")
    {
        await using var app = s.C.Db.NewApp();
        return await new PurchaseOrderService(app, new NumberSequenceService(app)).SaveAsync(new SavePurchaseCommand(company, orderId, version, key ?? Guid.NewGuid(), header, lines, s.C.Employee, "kupiec"));
    }

    private static async Task<uint> VersionOf(Setup s, long id)
    {
        await using var app = s.C.Db.NewApp();
        return (await app.PurchOrders.AsNoTracking().SingleAsync(o => o.RecId == id)).Version;
    }

    private static async Task<PurchaseResult> Confirm(Setup s, long id, Guid? key = null, uint? version = null)
    {
        await using var app = s.C.Db.NewApp();
        return await new PurchaseOrderService(app, new NumberSequenceService(app)).ConfirmAsync(new ConfirmPurchaseCommand("DEV1", id, version ?? await VersionOf(s, id), key ?? Guid.NewGuid(), Today, "uwagi", s.C.Employee, "kupiec"));
    }

    private static async Task<PurchaseResult> Act(Setup s, long id, string kind, string? reason, long? lineId = null, decimal? qty = null, uint? version = null)
    {
        await using var app = s.C.Db.NewApp();
        var svc = new PurchaseOrderService(app, new NumberSequenceService(app));
        var cmd = new PurchaseActionCommand("DEV1", id, version ?? await VersionOf(s, id), reason, s.C.Employee, "kupiec", lineId, qty);
        return kind switch { "Reopen" => await svc.ReopenAsync(cmd), "CancelDraft" => await svc.CancelDraftAsync(cmd), _ => await svc.CancelRemainderAsync(cmd) };
    }

    private static async Task<long> FirstLineAsync(Setup s, long order)
    {
        await using var app = s.C.Db.NewApp();
        return await app.PurchOrderLines.AsNoTracking().Where(l => l.PurchOrderId == order).OrderBy(l => l.LineNumber).Select(l => l.RecId).FirstAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Purchase_has_explicit_relations_units_sources_and_no_dead_identifiers(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var result = await Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine, price: 5m, pct: 10m, amount: 0.5m), Line(s, 3m) });
        Assert.True(result.Success, string.Join(";", result.Errors));
        Assert.Equal("ZK-0001", result.Number);

        await using var r = db.NewApp();
        var o = await r.PurchOrders.AsNoTracking().Include(x => x.Lines).SingleAsync();
        Assert.Equal(("DEV1", s.Vendor, s.Project, s.C.Db.Currency, PurchaseStatuses.Draft, "kupiec"), (o.DataAreaId, o.VendId, o.ProjId, o.CurrencyCode, o.PurchOrderStatus, o.CreatedByAccount));
        var lines = o.Lines.OrderBy(l => l.LineNumber).ToList();
        Assert.Equal(new[] { 1, 2 }, lines.Select(l => l.LineNumber));
        Assert.Equal((s.C.Item, s.C.Unit, s.SourceLine, 2m), (lines[0].ItemId, lines[0].Unit, lines[0].RefSalesOrderLine, lines[0].QtyOrdered)); // jednostka z kartoteki
        Assert.Equal(new[] { 8.5m, 15m }, lines.Select(l => l.TotalAmount));   // 2*5*0.9 - 0.5 oraz 3*5
        Assert.Null(lines[1].RefSalesOrderLine);                                 // jawnie bez zapotrzebowania
        Assert.Equal(0, await r.SalesInvoiceTables.CountAsync());               // zakup nie księguje faktury
        Assert.Equal((0, 0), (await r.SalesFulfillments.CountAsync(), await r.SettlementDrafts.CountAsync()));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Mixing_companies_projects_and_invalid_lines_is_rejected_atomically(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var foreignProject = await db.AddProjectAsync("DEV2", "P-DEV2", s.C.F.Cust2);
        var (_, otherLine) = await ConfirmedOrderAsync(s.C, "SO-P2");
        var draftOrder = await OrderAsync(s.C, "SO-P3");
        long draftLine;
        await using (var app = db.NewApp())
        {
            (await app.SalesOrders.SingleAsync(o => o.RecId == draftOrder)).ProjId = s.Project; // robocze zamówienie tego samego projektu
            await app.SaveChangesAsync();
        }
        await using (var read = db.NewApp())
            draftLine = await read.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == draftOrder).Select(l => l.RecId).FirstAsync();

        Assert.Contains("Projekt nie istnieje w tej spółce.", (await Save(s, Header(s, project: foreignProject), new[] { Line(s, 1m) })).Errors);
        Assert.Contains("Dostawca nie istnieje.", (await Save(s, Header(s, vendor: 999999), new[] { Line(s, 1m) })).Errors);
        Assert.Contains("Projekt nie istnieje w tej spółce.", (await Save(s, Header(s), new[] { Line(s, 1m) }, company: "DEV2")).Errors);
        Assert.Contains("innego projektu", (await Save(s, Header(s), new[] { Line(s, 1m, otherLine) })).Errors.Single());
        Assert.Contains("nie jest potwierdzone", (await Save(s, Header(s), new[] { Line(s, 1m, draftLine) })).Errors.Single());
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m, 999999) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), Array.Empty<PurchaseLineInput>())).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 0m) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1.00001m) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m, price: -1m) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m, pct: 101m) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m, price: 1m, amount: 5m) })).Outcome); // rabat > wartość
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m) with { ItemId = 999999 } })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m), Line(s, 1m, source: s.SourceLine) with { LineId = 12345 } })).Outcome);
        await using var r = db.NewApp();
        Assert.Equal((0, 0), (await r.PurchOrders.CountAsync(), await r.PurchOrderLines.CountAsync()));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Over_ordering_against_a_demand_is_blocked_and_shows_existing_assignments(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var first = await Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine) });  // całe zapotrzebowanie 2
        Assert.True(first.Success);

        var over = await Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine) });
        Assert.Equal(WorkOrderOutcome.Invalid, over.Outcome);
        Assert.Contains("ZK-0001: 2", over.Errors.Single());                         // pokazuje istniejące przypisania
        Assert.Contains("przekroczenie", over.Errors.Single());

        await using (var app = db.NewApp())
        {
            var demand = (await new PurchaseOrderService(app, new NumberSequenceService(app)).DemandAsync("DEV1", s.Project)).Single(d => d.SalesOrderLineId == s.SourceLine);
            Assert.Equal((2m, 2m, 0m), (demand.Demand, demand.Assigned, demand.Available));
        }

        // Anulowanie szkicu zwalnia zapotrzebowanie.
        Assert.True((await Act(s, first.OrderId!.Value, "CancelDraft", "pomyłka")).Success);
        Assert.True((await Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine) })).Success);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_orders_cannot_exceed_one_demand(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var results = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine) })));
        Assert.Equal(1, results.Count(r => r.Success));
        Assert.Equal(2, results.Count(r => r.Outcome == WorkOrderOutcome.Invalid));
        await using var r = db.NewApp();
        Assert.Equal(2m, await r.PurchOrderLines.Where(l => l.RefSalesOrderLine == s.SourceLine).SumAsync(l => l.QtyOrdered ?? 0m));

        // Ponowienie tego samego klucza (także równoległe) zwraca to samo zamówienie.
        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Save(s, Header(s), new[] { Line(s, 1m) }, key: key)));
        Assert.All(same, x => Assert.True(x.Success, string.Join(";", x.Errors)));
        Assert.Single(same.Select(x => x.OrderId).Distinct());
        Assert.Equal(2, await r.PurchOrders.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Confirmation_snapshot_stays_immutable_across_later_changes(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var saved = await Save(s, Header(s), new[] { Line(s, 4m, price: 5m) });
        var id = saved.OrderId!.Value;
        var key = Guid.NewGuid();

        Assert.Equal(WorkOrderOutcome.Conflict, (await Confirm(s, id, version: (await VersionOf(s, id)) + 1)).Outcome); // przestarzała wersja
        Assert.True((await Confirm(s, id, key)).Success);
        Assert.Equal(WorkOrderOutcome.Repeated, (await Confirm(s, id, key)).Outcome);                                     // ponowienie
        await using (var r0 = db.NewApp())
            Assert.Equal(1, await r0.PurchOrderConfirmations.CountAsync());

        // Potwierdzone zamówienie nie jest edytowalne zwykłą ścieżką.
        var line = await FirstLineAsync(s, id);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 5m, lineId: line) }, id, await VersionOf(s, id))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, id, "Reopen", " ")).Outcome);                                 // powód wymagany
        Assert.True((await Act(s, id, "Reopen", "dostawca zmienił cenę")).Success);

        Assert.True((await Save(s, Header(s), new[] { Line(s, 4m, lineId: line, price: 6m) }, id, await VersionOf(s, id))).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), Array.Empty<PurchaseLineInput>(), id, await VersionOf(s, id))).Outcome); // pustego nie potwierdzimy
        Assert.True((await Confirm(s, id)).Success);

        await using var r = db.NewApp();
        var confirmations = await r.PurchOrderConfirmations.AsNoTracking().Include(c => c.Lines).OrderBy(c => c.VersionNo).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, confirmations.Select(c => c.VersionNo));
        Assert.Equal((20m, 5m, "ZK-0001"), (confirmations[0].TotalAmount, confirmations[0].Lines.Single().Price, confirmations[0].PurchOrderNumber)); // v1 niezmieniona
        Assert.Equal((24m, 6m), (confirmations[1].TotalAmount, confirmations[1].Lines.Single().Price));
        Assert.Equal((s.C.Item, s.C.Unit), (confirmations[0].Lines.Single().ItemId, confirmations[0].Lines.Single().UnitId));
        Assert.False(string.IsNullOrEmpty(confirmations[0].Lines.Single().ItemCode));
        Assert.Equal(new[] { "Reopen" }, await r.PurchOrderChanges.AsNoTracking().Select(c => c.Action).ToListAsync());
        Assert.Equal(PurchaseStatuses.Confirmed, (await r.PurchOrders.AsNoTracking().SingleAsync()).PurchOrderStatus);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Only_the_unexecuted_part_can_be_cancelled(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var id = (await Save(s, Header(s), new[] { Line(s, 10m) })).OrderId!.Value;
        var line = await FirstLineAsync(s, id);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, id, "CancelRemainder", "x", line, 1m)).Outcome); // robocze: nie ma czego anulować tą ścieżką
        Assert.True((await Confirm(s, id)).Success);

        await using (var app = db.NewApp())
        {
            (await app.PurchOrderLines.SingleAsync(l => l.RecId == line)).QtyRecieved = 4m;            // przyjęcie (US-023) symulowane w bazie
            await app.SaveChangesAsync();
        }

        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, id, "CancelRemainder", " ", line, 1m)).Outcome);     // powód
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, id, "CancelRemainder", "x", line, 0m)).Outcome);
        var tooMuch = await Act(s, id, "CancelRemainder", "x", line, 7m);                                         // otwarte tylko 6
        Assert.Equal(WorkOrderOutcome.Invalid, tooMuch.Outcome);
        Assert.Contains("tylko niewykonaną część: 6", tooMuch.Errors.Single());
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, id, "CancelRemainder", "x", 999999, 1m)).Outcome);
        Assert.True((await Act(s, id, "CancelRemainder", "rezygnacja", line, 6m)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, id, "CancelRemainder", "x", line, 1m)).Outcome);      // nic już nie zostało

        await using var r = db.NewApp();
        var l = await r.PurchOrderLines.AsNoTracking().SingleAsync();
        Assert.Equal((10m, 4m, 6m), (l.QtyOrdered, l.QtyRecieved, l.QtyCancelled));
        Assert.Equal(1, await r.PurchOrderConfirmations.CountAsync());                                           // dziennik potwierdzenia nietknięty

        // Po otwarciu warunków nie zejdziemy z ilością poniżej przyjętej i anulowanej, ani nie usuniemy pozycji.
        Assert.True((await Act(s, id, "Reopen", "zmiana")).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 9m, lineId: line) }, id, await VersionOf(s, id))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 3m) }, id, await VersionOf(s, id))).Outcome);
        Assert.Equal(1, await r.PurchOrderLines.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Purchase_revision_cannot_reclassify_an_existing_receipt_even_after_reversal(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);
        Assert.True((await Receive(s, order, line, 4m)).Success);
        var otherProject = await db.AddProjectAsync("DEV1", "PUR-OTHER", s.C.F.Cust1);
        long otherVendor, otherCurrency;
        long replacementItem;
        long alternateUnitId;
        await using (var seed = db.NewApp())
        {
            var project = await seed.ProjTables.SingleAsync(p => p.RecId == otherProject);
            project.IsActive = true;
            var vendor = new VendTable { VendAlias = "PUR-OTHER", VendName = "Inny dostawca" };
            var currency = new CurrencyTable { CurrencyCode = "EUR", CurrencyName = "Euro", IsActive = true };
            seed.AddRange(vendor, currency);
            await seed.SaveChangesAsync();
            otherVendor = vendor.RecId;
            otherCurrency = currency.RecId;
            var original = await seed.InventTables.SingleAsync(i => i.RecId == s.C.Item);
            var alternateUnit = new UnitTable { UnitId = "PUR-OTHER", UnitName = "Inna jednostka", IsActive = true };
            seed.Add(alternateUnit);
            await seed.SaveChangesAsync();
            var other = new InventTable
            {
                DataAreaId = "DEV1", ItemKind = original.ItemKind, FulfillmentMethod = original.FulfillmentMethod, ItemId = "PUR-REPLACEMENT", ItemName = "Inny towar", IsActive = true, UnitId = alternateUnit.RecId,
                CurrencyId = original.CurrencyId, VendorId = original.VendorId, InventGroupId = original.InventGroupId,
                InventTypeId = original.InventTypeId, PackQty = 1m
            };
            seed.Add(other);
            await seed.SaveChangesAsync();
            replacementItem = other.RecId;
            alternateUnitId = alternateUnit.RecId;
        }
        Assert.True((await Act(s, order, "Reopen", "zmiana ceny")).Success);

        async Task AssertRefusedIdentities()
        {
            var version = await VersionOf(s, order);
            var newProject = await Save(s, Header(s, project: otherProject), new[] { Line(s, 10m, lineId: line) }, order, version);
            Assert.Equal(WorkOrderOutcome.Invalid, newProject.Outcome);
            Assert.Contains("historię przyjęć", newProject.Errors.Single());
            var newVendor = await Save(s, Header(s, vendor: otherVendor), new[] { Line(s, 10m, lineId: line) }, order, version);
            Assert.Equal(WorkOrderOutcome.Invalid, newVendor.Outcome);
            Assert.Contains("historię przyjęć", newVendor.Errors.Single());
            var newCurrency = await Save(s, Header(s) with { CurrencyId = otherCurrency }, new[] { Line(s, 10m, lineId: line) }, order, version);
            Assert.Equal(WorkOrderOutcome.Invalid, newCurrency.Outcome);
            Assert.Contains("historię przyjęć", newCurrency.Errors.Single());
            var newItem = await Save(s, Header(s), new[] { Line(s, 10m, lineId: line) with { ItemId = replacementItem } }, order, version);
            Assert.Equal(WorkOrderOutcome.Invalid, newItem.Outcome);
            Assert.Contains("Nie można zmienić kartoteki", newItem.Errors.Single());
        }

        await AssertRefusedIdentities();
        Assert.True((await ReverseReceipt(s, await ReceiptIdAsync(s))).Success);
        Assert.Equal(0m, await ReceivedAsync(s, line));
        await AssertRefusedIdentities();

        await using (var catalog = db.NewApp())
        {
            var item = await catalog.InventTables.SingleAsync(i => i.RecId == s.C.Item);
            item.UnitId = alternateUnitId;
            await catalog.SaveChangesAsync();
        }

        var revisionVersion = await VersionOf(s, order);
        Assert.True((await Save(s, Header(s), new[] { Line(s, 12m, lineId: line, price: 6m) }, order, revisionVersion)).Success);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Save(s, Header(s), new[] { Line(s, 13m, lineId: line, price: 6m) },
            order, revisionVersion)).Outcome);
        Assert.True((await Confirm(s, order)).Success);

        await using var verify = db.NewApp();
        var restored = await verify.PurchOrderLines.SingleAsync(l => l.RecId == line);
        Assert.Equal(s.C.Item, restored.ItemId);
        Assert.Equal(s.C.Unit, restored.Unit);
        Assert.Equal((12m, 6m), (restored.QtyOrdered, restored.Price));
        Assert.Equal(s.Project, (await verify.PurchOrders.SingleAsync(o => o.RecId == order)).ProjId);
        Assert.Equal(1, await verify.PurchOrderReceipts.CountAsync());
        Assert.Equal(1, await verify.PurchOrderReceiptReversals.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_constraints_back_the_purchase_rules(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var id = (await Save(s, Header(s), new[] { Line(s, 2m) })).OrderId!.Value;

        async Task<string> InsertOrder(Action<PurchOrder> adjust)
        {
            await using var app = db.NewApp();
            var o = new PurchOrder
            {
                DataAreaId = "DEV1", PurchOrderId = "X-" + Guid.NewGuid().ToString("N")[..6], RequestKey = Guid.NewGuid(), VendId = s.Vendor, ProjId = s.Project,
                CurrencyCode = db.Currency, PurchOrderStatus = 0, CreatedByAccount = "x"
            };
            adjust(o);
            app.PurchOrders.Add(o);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_PurchOrder_Status", await InsertOrder(o => o.PurchOrderStatus = 9));
        Assert.Contains("FK_PurchOrder_Project", await InsertOrder(o => o.DataAreaId = "DEV2"));        // projekt innej spółki
        Assert.Contains("FK_PurchOrder_Vendor", await InsertOrder(o => o.VendId = 999999));
        Assert.Contains("UQ_PurchOrder_Company_Number", await InsertOrder(o => o.PurchOrderId = "ZK-0001"));

        async Task<string> UpdateLine(Action<PurchOrderLine> adjust)
        {
            await using var app = db.NewApp();
            var l = await app.PurchOrderLines.SingleAsync(x => x.PurchOrderId == id);
            adjust(l);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_PurchOrderLine_Executed", await UpdateLine(l => l.QtyCancelled = 3m));
        Assert.Contains("CK_PurchOrderLine_Executed", await UpdateLine(l => l.QtyRecieved = 3m));
        Assert.Contains("CK_PurchOrderLine_Qty", await UpdateLine(l => l.QtyOrdered = 0m));
        Assert.Contains("FK_PurchOrderLine_Unit", await UpdateLine(l => l.Unit = 999999));
        Assert.Contains("FK_PurchOrderLine_SourceSalesLine", await UpdateLine(l => l.RefSalesOrderLine = 999999));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_requires_maintain_and_confirm_rights_and_scopes_to_the_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var c = s.C;
        var existing = (await Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine) })).OrderId!.Value;
        string email;
        await using (var read = db.NewApp())
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == c.Employee)).Email!;
        var user = email.Split('@')[0];
        void Npgsql<TContext>(IServiceCollection sv, string schema) where TContext : DbContext
        {
            sv.RemoveAll<DbContextOptions<TContext>>();
            foreach (var d in sv.Where(d => d.ServiceType.IsGenericType && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                         && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
                sv.Remove(d);
            sv.AddDbContext<TContext>(x => x.UseNpgsql(db.ConnectionString, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        }
        using var factory = new AppFactory(configure: sv => { Npgsql<AuthDbContext>(sv, "auth"); Npgsql<AppDbContext>(sv, "erp"); });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        var token = FormToken(await client.GetStringAsync("/Company/Select"));
        async Task Grant(string right)
        {
            using var scope = factory.Services.CreateScope();
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>().GrantAsync(dev1, account, right, "adm", null));
        }
        Task<HttpResponseMessage> Post(string path, Dictionary<string, string> f) => client.PostAsync(path + "?company=DEV1", new FormUrlEncodedContent(f));
        Dictionary<string, string> Form(string qty) => new()
        {
            ["__RequestVerificationToken"] = token, ["RequestKey"] = Guid.NewGuid().ToString(), ["VendorId"] = s.Vendor.ToString(), ["ProjectId"] = s.Project.ToString(),
            ["CurrencyId"] = db.Currency.ToString(), ["Lines[0].ItemId"] = c.Item.ToString(), ["Lines[0].Qty"] = qty, ["Lines[0].Price"] = "5",
            ["Lines[0].SourceSalesLineId"] = s.SourceLine.ToString()
        };

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/PurchOrders/Create?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/PurchOrders/Create", Form("1"))).StatusCode);
        await Grant(OperationRights.PurchaseOrderMaintain);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/PurchOrders/Create", Form("1"))).StatusCode);   // zapotrzebowanie wyczerpane (2 z 2)
        long foreignItem;
        await using (var app = db.NewApp())
        {
            var item = await app.InventTables.AsNoTracking().SingleAsync(i => i.RecId == c.Item);
            item.RecId = 0;
            item.DataAreaId = "DEV2";
            item.ItemId = "DEV2-PURCH";
            app.InventTables.Add(item);
            await app.SaveChangesAsync();
            foreignItem = item.RecId;
        }
        Assert.DoesNotContain("DEV2-PURCH", await client.GetStringAsync("/PurchOrders/Create?company=DEV1"));
        var foreignForm = Form("1");
        foreignForm.Remove("Lines[0].SourceSalesLineId");
        foreignForm["Lines[0].ItemId"] = foreignItem.ToString();
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/PurchOrders/Create", foreignForm)).StatusCode);
        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                """UPDATE erp."PurchOrderLine" SET "ItemId" = @item WHERE "PurchOrderId" = @order""", sql);
            cmd.Parameters.AddWithValue("item", foreignItem);
            cmd.Parameters.AddWithValue("order", existing);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_PurchOrderLine_ItemCompany"), (ex.SqlState, ex.ConstraintName));
        }

        var withoutSource = Form("3"); withoutSource.Remove("Lines[0].SourceSalesLineId");
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/PurchOrders/Create", withoutSource)).StatusCode);
        Assert.Equal(2, await CountAsync(db));

        Dictionary<string, string> Confirm() => new() { ["__RequestVerificationToken"] = token, ["id"] = existing.ToString(), ["version"] = VersionOf(s, existing).Result.ToString(), ["requestKey"] = Guid.NewGuid().ToString() };
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/PurchOrders/Confirm", Confirm())).StatusCode);   // potwierdzenie to osobne prawo
        await Grant(OperationRights.PurchaseOrderConfirm);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/PurchOrders/Confirm", Confirm())).StatusCode);
        var details = WebUtility.HtmlDecode(await client.GetStringAsync($"/PurchOrders/Details/{existing}?company=DEV1"));
        Assert.Contains("ZK-0001", details);
        Assert.Contains("Potwierdzone", details);
        Assert.Contains("potwierdzenie v1", details);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/PurchOrders/Details/{existing}?company=DEV2")).StatusCode);
    }

    private static async Task<int> CountAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
        return await app.PurchOrders.CountAsync();
    }
}
