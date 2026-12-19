using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>Kwota jednej miary w jednej walucie dokumentów; kwot różnych walut nigdy nie sumujemy (P06).</summary>
public sealed record MeasureAmount(string Currency, decimal Amount, int Documents);

/// <summary>
/// Jedna miara projektu (spec. 04, 7.4). Miary są rozłączne: nie dodaje się ich do siebie ani nie traktuje jako kolejnych
/// etapów jednej kwoty. Miara niedostępna ma powód zamiast kwoty zero, żeby brak danych nie wyglądał jak wynik.
/// </summary>
public sealed record ProjectMeasure(string Code, string Name, string Source, bool Available, string? Note, IReadOnlyList<MeasureAmount> Amounts);

/// <summary>
/// Przeszkoda w zamknięciu projektu: otwarta część dokumentu, którą trzeba wyjaśnić przed zamknięciem. Ilości są podawane
/// per pozycja z jednostką utrwaloną w potwierdzeniu; ilości różnych pozycji (i jednostek) nie są sumowane.
/// </summary>
public sealed record ProjectCloseIssue(string Code, string Document, string Message, int? LineNumber = null, decimal? Qty = null, string? Unit = null);

/// <summary>Mierniki projektu i przegląd gotowości do zamknięcia (TSK-030).</summary>
public sealed record ProjectMeasuresResult(
    IReadOnlyList<ProjectMeasure> Measures, IReadOnlyList<ProjectCloseIssue> CloseIssues, IReadOnlyList<string> NotChecked)
{
    public ProjectMeasure Get(string code) => Measures.Single(m => m.Code == code);
}

public static class ProjectMeasureCodes
{
    public const string Forecast = "FORECAST";
    public const string Contracted = "CONTRACTED";
    public const string Executed = "EXECUTED";
    public const string SettlementDrafts = "SETTLEMENT_DRAFTS";
    public const string Settled = "SETTLED";
    public const string Exported = "EXPORTED";
    public const string Budget = "BUDGET";
    public const string Costs = "COSTS";
}

public static class ProjectCloseIssueCodes
{
    public const string DraftOrder = "DRAFT_ORDER";
    public const string OrderInRevision = "ORDER_IN_REVISION";
    public const string OpenOrderQuantity = "OPEN_ORDER_QTY";
    public const string UnsettledExecution = "UNSETTLED_EXECUTION";
}

/// <summary>Wynik oceny zamknięcia projektu: dozwolone wprost, dozwolone jako wyjątek z powodem albo odrzucone.</summary>
public sealed record ProjectCloseDecision(bool Allowed, bool IsException, string? Error);

/// <summary>
/// Reguła zamknięcia projektu (spec. 04, 7.4; US-015 kryterium 4). Projekt bez otwartych części można zamknąć z prawem
/// <see cref="Gr8B.Security.OperationRights.ProjectMaintain"/>. Otwarte części wymagają osobnego prawa
/// <see cref="Gr8B.Security.OperationRights.ProjectCloseWithException"/> i powodu, który trafia do historii zamknięcia.
/// Wywołuje ją przejście fazy projektu na zamknięty (pozostała część TSK-029).
/// </summary>
public static class ProjectClosePolicy
{
    public const int MinReasonLength = 10;

    public static ProjectCloseDecision Decide(ProjectMeasuresResult measures, bool hasExceptionRight, string? reason)
    {
        if (measures.CloseIssues.Count == 0)
            return new(true, false, null);
        if (!hasExceptionRight)
            return new(false, false, $"Projekt ma otwarte części ({measures.CloseIssues.Count}). Zamknięcie z wyjątkiem wymaga prawa „{Gr8B.Security.OperationRights.NameOf(Gr8B.Security.OperationRights.ProjectCloseWithException)}”.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < MinReasonLength)
            return new(false, true, $"Podaj powód zamknięcia z wyjątkiem (co najmniej {MinReasonLength} znaków).");
        return new(true, true, null);
    }
}

public interface IProjectMeasuresService
{
    /// <summary>Mierniki projektu w spółce; null, gdy projekt nie istnieje w tej spółce.</summary>
    Task<ProjectMeasuresResult?> ForProjectAsync(string dataAreaId, long projectId, CancellationToken ct = default);
}

/// <summary>
/// TSK-030: rozdzielone miary projektu bez podwójnego liczenia i przegląd otwartych części przed zamknięciem.
/// <list type="bullet">
/// <item>Prognoza: oferty projektu niezamienione na zamówienie. Osobno od zamówień.</item>
/// <item>Zakontraktowane: ostatnie potwierdzone warunki zamówień po odjęciu anulowanej reszty.</item>
/// <item>Wykonane: zaakceptowane realizacje (po odwróceniach) wycenione potwierdzonymi warunkami sprzedaży.</item>
/// <item>Szkice rozliczeń: dokumenty robocze, które nie są przychodem księgowym ani rozliczeniem.</item>
/// </list>
/// Zatwierdzone rozliczenie (TSK-035), eksport (US-020) i koszty (P08) nie mają jeszcze źródła danych i są pokazane jako niedostępne.
/// Wycena części pozycji to udział w kwocie pozycji wg ilości (jak w szkicu rozliczenia), wstępnie do czasu profilu P06.
/// </summary>
public sealed class ProjectMeasuresService : IProjectMeasuresService
{
    private readonly AppDbContext _db;
    private readonly IOrderExecutionReader _execution;
    private readonly IFulfillmentAllocationReader _allocations;

    public ProjectMeasuresService(AppDbContext db, IOrderExecutionReader execution, IFulfillmentAllocationReader allocations)
    {
        _db = db;
        _execution = execution;
        _allocations = allocations;
    }

    public async Task<ProjectMeasuresResult?> ForProjectAsync(string dataAreaId, long projectId, CancellationToken ct = default)
    {
        var project = await _db.ProjTables.AsNoTracking().InCompany(dataAreaId).Where(p => p.RecId == projectId)
            .Select(p => new { p.RecId, p.BudgetAmount, p.CurrencyCode }).FirstOrDefaultAsync(ct);
        if (project == null) return null;

        var currencies = await _db.CurrencyTables.AsNoTracking().ToDictionaryAsync(c => c.RecId, c => c.CurrencyCode, ct);
        string CurrencyOf(long? id) => id != null && currencies.TryGetValue(id.Value, out var code) ? code : "?";

        var measures = new List<ProjectMeasure>();
        var issues = new List<ProjectCloseIssue>();

        // Prognoza z aktywnych ofert projektu (robocze i wydane, po stabilnych kodach stanów), niezamienionych na zamówienie.
        // Oferty utracone, potwierdzone (zamówienie liczy się w kontrakcie) i w innych stanach nie są prognozą.
        var quotations = await _db.SalesQuotationTables.AsNoTracking().InCompany(dataAreaId)
            .Where(q => q.ProjectId == projectId && q.SalesOrderId == null
                        && (q.SalesQuotationStatusNavigation.StatusCode == QuotationStatusCodes.Draft
                            || q.SalesQuotationStatusNavigation.StatusCode == QuotationStatusCodes.Released))
            .Select(q => new { q.CurrencyCode, Amount = q.SalesQuotationLines.Sum(l => (decimal?)l.LineAmount) ?? 0m })
            .ToListAsync(ct);
        measures.Add(new ProjectMeasure(ProjectMeasureCodes.Forecast, "Prognoza (oferty)", "Aktywne oferty projektu (robocze i wydane) bez zamówienia", true,
            "Prognoza nie jest dodawana do wartości zamówień. Oferty utracone i potwierdzone nie są prognozą. Szanse sprzedaży nie są przypisane do projektu.",
            Group(quotations.Select(q => (CurrencyOf(q.CurrencyCode), q.Amount)))));

        // Zamówienia projektu z ostatnim potwierdzeniem; zamówienie bez potwierdzenia jest robocze i nie ma kontraktu.
        var orders = await _db.SalesOrders.AsNoTracking().InCompany(dataAreaId).Where(o => o.ProjId == projectId)
            .Select(o => new { o.RecId, o.SalesOrderId, StatusCode = o.SalesOrderStatusNavigation.StatusCode })
            .ToListAsync(ct);
        var orderIds = orders.Select(o => o.RecId).ToList();
        var confirmations = await _db.SalesOrderConfirmations.AsNoTracking().Include(c => c.Lines)
            .Where(c => orderIds.Contains(c.SalesOrderRecId) && c.DataAreaId == dataAreaId)
            .ToListAsync(ct);
        var terms = confirmations.GroupBy(c => c.SalesOrderRecId).ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.VersionNo).First());
        var termLineIds = terms.Values.SelectMany(t => t.Lines).Select(l => l.SalesOrderLineRecId).ToList();
        var cancelled = await _db.SalesOrderLines.AsNoTracking().Where(l => termLineIds.Contains(l.RecId))
            .ToDictionaryAsync(l => l.RecId, l => l.QtyCancelled, ct);
        var accepted = await _execution.AcceptedQtyAsync(termLineIds, ct);

        var contracted = new List<(string, decimal)>();
        var executed = new List<(string, decimal)>();
        foreach (var order in orders)
        {
            if (!terms.TryGetValue(order.RecId, out var t))
            {
                issues.Add(new(ProjectCloseIssueCodes.DraftOrder, order.SalesOrderId, "Zamówienie robocze bez potwierdzenia: potwierdź je albo usuń z projektu."));
                continue;
            }
            var currency = CurrencyOf(t.CurrencyCode);
            decimal orderContracted = 0m, orderExecuted = 0m;
            var openLines = new List<ProjectCloseIssue>();
            foreach (var line in t.Lines.Where(l => l.Qty > 0m).OrderBy(l => l.LineNumber))
            {
                var lineCancelled = cancelled.GetValueOrDefault(line.SalesOrderLineRecId);
                var lineAccepted = accepted.GetValueOrDefault(line.SalesOrderLineRecId);
                orderContracted += Share(line, line.Qty - lineCancelled);
                orderExecuted += Share(line, lineAccepted);
                var open = Math.Max(0m, line.Qty - lineCancelled - lineAccepted);
                // Każda pozycja osobno, z jednostką potwierdzenia: 3 szt. i 2 h to dwie przeszkody, nie „5”.
                if (open > 0m)
                    openLines.Add(new(ProjectCloseIssueCodes.OpenOrderQuantity, order.SalesOrderId,
                        $"Pozycja {line.LineNumber}: otwarta ilość do wykonania {open:0.####} {line.UnitCode}. Wykonaj ją albo anuluj resztę zamówienia.",
                        line.LineNumber, open, line.UnitCode));
            }
            contracted.Add((currency, orderContracted));
            if (orderExecuted != 0m) executed.Add((currency, orderExecuted));
            if (order.StatusCode == OrderStatusCodes.Revision)
                issues.Add(new(ProjectCloseIssueCodes.OrderInRevision, order.SalesOrderId, "Zamówienie jest otwarte do zmiany warunków: potwierdź nową wersję."));
            issues.AddRange(openLines);
        }
        measures.Add(new ProjectMeasure(ProjectMeasureCodes.Contracted, "Zakontraktowane", "Ostatnie potwierdzenie zamówień minus anulowana reszta", true,
            "Zamówienia robocze nie są kontraktem.", Group(contracted)));
        measures.Add(new ProjectMeasure(ProjectMeasureCodes.Executed, "Wykonane", "Zaakceptowane realizacje po odwróceniach, wg potwierdzonych warunków", true,
            null, Group(executed)));

        // Wykonanie, które nie zostało jeszcze zajęte przez zatwierdzone rozliczenie, jest otwartą częścią projektu.
        var fulfillmentLines = await _db.SalesFulfillmentLines.AsNoTracking()
            .Where(l => orderIds.Contains(l.Fulfillment.SalesOrderRecId))
            .Select(l => new { l.RecId, l.Qty, Order = l.Fulfillment.SalesOrderRecId, l.SalesOrderLineRecId }).ToListAsync(ct);
        var fulfillmentIds = fulfillmentLines.Select(l => l.RecId).ToList();
        var reversed = await _db.SalesFulfillmentReversals.AsNoTracking().Where(r => fulfillmentIds.Contains(r.FulfillmentLineRecId))
            .GroupBy(r => r.FulfillmentLineRecId).Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) }).ToDictionaryAsync(x => x.Key, x => x.Qty, ct);
        var allocated = await _allocations.AllocatedQtyAsync(fulfillmentIds, ct);
        // Pozycja i jednostka z ostatniego potwierdzenia; ilości sumowane tylko w obrębie jednej pozycji (jedna jednostka).
        var termLines = terms.Values.SelectMany(t => t.Lines).ToDictionary(l => l.SalesOrderLineRecId);
        var orderLineInfo = await _db.SalesOrderLines.AsNoTracking().Where(l => orderIds.Contains(l.SalesOrderId))
            .Select(l => new { l.RecId, l.LineNumber, Unit = l.Unit != null ? l.Unit.UnitId : null }).ToDictionaryAsync(l => l.RecId, ct);
        foreach (var group in fulfillmentLines.GroupBy(l => (l.Order, l.SalesOrderLineRecId)).OrderBy(g => g.Key.Order))
        {
            var unsettled = group.Sum(l => Math.Max(0m, l.Qty - reversed.GetValueOrDefault(l.RecId) - allocated.GetValueOrDefault(l.RecId)));
            if (unsettled <= 0m) continue;
            var (lineNumber, unit) = termLines.TryGetValue(group.Key.SalesOrderLineRecId, out var tl) ? (tl.LineNumber, tl.UnitCode)
                : orderLineInfo.TryGetValue(group.Key.SalesOrderLineRecId, out var ol) ? (ol.LineNumber, ol.Unit ?? "?") : (0, "?");
            issues.Add(new(ProjectCloseIssueCodes.UnsettledExecution, orders.First(o => o.RecId == group.Key.Order).SalesOrderId,
                $"Pozycja {lineNumber}: wykonana ilość bez zatwierdzonego rozliczenia {unsettled:0.####} {unit}.", lineNumber, unsettled, unit));
        }

        var drafts = await _db.SettlementDrafts.AsNoTracking()
            .Where(d => d.DataAreaId == dataAreaId && d.ProjectRecId == projectId && d.Status != SettlementDraftStatuses.Cancelled)
            .Select(d => new { d.CurrencyCode, d.NetAmount }).ToListAsync(ct);
        measures.Add(new ProjectMeasure(ProjectMeasureCodes.SettlementDrafts, "Szkice rozliczeń", "Dokumenty robocze rozliczenia (niezatwierdzone)", true,
            "Szkic nie jest przychodem księgowym ani fakturą i nie zajmuje ilości. Ta sama realizacja może być w kilku szkicach.",
            Group(drafts.Select(d => (CurrencyOf(d.CurrencyCode), d.NetAmount)))));
        measures.Add(Unavailable(ProjectMeasureCodes.Settled, "Przygotowane do rozliczenia (zatwierdzone)",
            "Zatwierdzanie dokumentów roboczych (TSK-035) nie jest jeszcze dostępne."));
        measures.Add(Unavailable(ProjectMeasureCodes.Exported, "Przekazane / zaimportowane",
            "Eksport do Optimy i potwierdzenia importu (US-020) nie są jeszcze dostępne."));

        measures.Add(project.BudgetAmount == null
            ? Unavailable(ProjectMeasureCodes.Budget, "Budżet", "Projekt nie ma budżetu.")
            : project.CurrencyCode == null
                ? Unavailable(ProjectMeasureCodes.Budget, "Budżet", "Budżet nie ma waluty projektu, więc nie można go pokazać obok kwot dokumentów.")
                : new ProjectMeasure(ProjectMeasureCodes.Budget, "Budżet", "Karta projektu", true, null,
                    new[] { new MeasureAmount(CurrencyOf(project.CurrencyCode), project.BudgetAmount.Value, 1) }));
        measures.Add(Unavailable(ProjectMeasureCodes.Costs, "Koszty (zakupy, praca, produkcja)",
            "Model kosztów operacyjnych wymaga decyzji P08; koszty nie są wyliczane."));

        var notChecked = new[]
        {
            "Eksporty i wynik importu w Optimie (US-020) — brak danych do sprawdzenia.",
            "Zlecenia pracy, zakupy i produkcja projektu (EP-05) są prowadzone w systemie, ale ten przegląd ich nie sprawdza — otwarte dokumenty EP-05 wymagają weryfikacji przed zamknięciem."
        };
        return new ProjectMeasuresResult(measures, issues, notChecked);
    }

    /// <summary>Udział w kwocie pozycji wg ilości; wstępnie, do czasu zatwierdzonego profilu kalkulacji (P06).</summary>
    private static decimal Share(SalesOrderConfirmationLine line, decimal qty)
        => qty == line.Qty ? line.TotalLineAmount : decimal.Round(line.TotalLineAmount * qty / line.Qty, 2, MidpointRounding.AwayFromZero);

    private static IReadOnlyList<MeasureAmount> Group(IEnumerable<(string Currency, decimal Amount)> items)
        => items.GroupBy(i => i.Currency).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new MeasureAmount(g.Key, g.Sum(i => i.Amount), g.Count())).ToList();

    private static ProjectMeasure Unavailable(string code, string name, string reason)
        => new(code, name, "—", false, reason, Array.Empty<MeasureAmount>());
}
