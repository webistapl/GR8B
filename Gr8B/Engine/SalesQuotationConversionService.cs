using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ConvertQuotationCommand(string DataAreaId, long QuotationId, long VersionRecId, long OrderTypeId, QuotationActor Actor);

public sealed record ConvertQuotationResult(QuotationOutcome Outcome, long? OrderRecId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is QuotationOutcome.Done or QuotationOutcome.Repeated;
}

/// <summary>
/// TSK-023/024 / US-012: konwersja wydanej wersji oferty do jednego roboczego zamówienia. Warunki i pozycje pochodzą
/// z migawki wersji (nie z bieżących kartotek ani szkicu oferty). Nagłówek, pozycje i odnośniki powstają w jednej
/// transakcji; błąd nie zostawia częściowego zamówienia. Jedna oferta daje najwyżej jedno zamówienie (unikalny indeks
/// PostgreSQL): ponowienie dla tej samej wersji zwraca istniejące zamówienie, a inna wersja tej oferty jest odrzucana.
/// </summary>
public sealed class SalesQuotationConversionService
{
    public const string NumberSequenceCode = "SO";

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly Func<DateOnly> _today;

    public SalesQuotationConversionService(AppDbContext db, INumberSequenceService numbers, Func<DateOnly>? today = null)
    {
        _db = db;
        _numbers = numbers;
        _today = today ?? (() => DateOnly.FromDateTime(DateTime.UtcNow));
    }

    private static ConvertQuotationResult Fail(QuotationOutcome outcome, params string[] errors) => new(outcome, null, errors);

    public async Task<ConvertQuotationResult> ConvertAsync(ConvertQuotationCommand cmd, CancellationToken ct = default)
    {
        var quotation = await _db.SalesQuotationTables.AsNoTracking().InCompany(cmd.DataAreaId)
            .Include(q => q.SalesQuotationStatusNavigation)
            .SingleOrDefaultAsync(q => q.RecId == cmd.QuotationId, ct);
        if (quotation == null)
            return Fail(QuotationOutcome.NotFound, "Oferta nie istnieje w tej spółce.");
        var version = await _db.SalesQuotationVersions.AsNoTracking().InCompany(cmd.DataAreaId).Include(v => v.Lines)
            .SingleOrDefaultAsync(v => v.RecId == cmd.VersionRecId && v.QuotationRecId == quotation.RecId, ct);
        if (version == null)
            return Fail(QuotationOutcome.NotFound, "Wersja nie należy do tej oferty w tej spółce.");

        var existing = await ExistingAsync(quotation.RecId, ct);
        if (existing != null)
            return Existing(existing, version.RecId);

        var errors = new List<string>();
        if (quotation.SalesQuotationStatusNavigation?.StatusCode != QuotationStatusCodes.Released)
            return Fail(QuotationOutcome.Conflict, "Konwertować można tylko wydaną ofertę. Szkic nowej wersji trzeba najpierw wydać.");
        var latest = await _db.SalesQuotationVersions.AsNoTracking().Where(v => v.QuotationRecId == quotation.RecId).MaxAsync(v => v.VersionNo, ct);
        if (version.VersionNo != latest)
            return Fail(QuotationOutcome.Conflict, $"Wersja {version.VersionNo} została zastąpiona wersją {latest}. Konwertować można tylko najnowszą wydaną wersję.");
        if (version.ValidUntilDate < _today())
            errors.Add($"Wersja {version.VersionNo} jest nieważna od {version.ValidUntilDate:yyyy-MM-dd}. Otwórz nową wersję z przedłużoną ważnością i wydaj ją.");

        var customerError = await MasterDataReferences.CustomerErrorAsync(_db, cmd.DataAreaId, version.CustId, ct: ct);
        if (customerError != null) errors.Add(customerError);
        if (version.ProjectRecId != null && !await _db.ProjTables.InCompany(cmd.DataAreaId).AnyAsync(p => p.RecId == version.ProjectRecId && p.IsActive, ct))
            errors.Add("Projekt wskazany w ofercie nie jest aktywny w tej spółce.");
        if (cmd.OrderTypeId <= 0 || !await _db.OrderTypeTables.AnyAsync(t => t.RecId == cmd.OrderTypeId, ct))
            errors.Add("Wybierz typ zamówienia.");
        var confirmedStatus = await _db.SalesQuotationStatuses.AsNoTracking()
            .Where(s => s.IsActive && s.StatusCode == QuotationStatusCodes.Confirmed).Select(s => s.RecId).Take(2).ToListAsync(ct);
        if (confirmedStatus.Count != 1)
            errors.Add($"Słownik statusów ofert wymaga dokładnie jednego aktywnego stanu {QuotationStatusCodes.Confirmed}.");
        var draftStatus = await _db.SalesOrderStatuses.AsNoTracking().Where(s => s.IsActive && s.IsDefault).Select(s => s.RecId).Take(2).ToListAsync(ct);
        if (draftStatus.Count != 1)
            errors.Add("Brak jednego aktywnego domyślnego statusu zamówienia roboczego w słowniku statusów.");
        if (version.Lines.Count == 0)
            errors.Add("Wersja oferty nie ma pozycji.");
        var itemIds = version.Lines.Select(l => l.ItemId).Distinct().ToList();
        var activeItems = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => itemIds.Contains(i.RecId) && i.IsActive).Select(i => i.RecId).ToListAsync(ct);
        foreach (var l in version.Lines.OrderBy(l => l.LineNum))
        {
            var label = $"Pozycja {l.LineNum}: ";
            if (!activeItems.Contains(l.ItemId)) errors.Add(label + "towar jest wycofany; zamówienie wymaga nowej wersji oferty.");
            // Zamówienie przechowuje ilość i cenę z 4 miejscami, a kwotę liczy z zaokrągleniem do 2 miejsc (profil P06 otwarty).
            // Konwersja nie może po cichu zmienić uzgodnionych wartości wersji.
            if (l.Qty != decimal.Round(l.Qty, 4) || l.SalesPrice != decimal.Round(l.SalesPrice, 4))
                errors.Add(label + "ilość lub cena ma więcej niż 4 miejsca po przecinku i nie zmieści się w zamówieniu bez zmiany.");
            // Ten sam wzór co zamówienie (US-011): rabat procentowy, potem kwotowy z migawki wersji.
            else if (SalesOrderConfirmationService.LineTotal(l.Qty, l.SalesPrice, l.DiscountPercent, l.DiscountAmount) != l.LineAmount)
                errors.Add(label + $"kwota wersji {l.LineAmount:0.######} różni się od kwoty zamówienia po zaokrągleniu; zasady zaokrągleń wymagają decyzji P06.");
        }
        if (errors.Count > 0)
            return new(QuotationOutcome.Invalid, null, errors);

        string number;
        try
        {
            number = await _numbers.GetNextNumberAsync(NumberSequenceCode, cmd.DataAreaId, cmd.Actor.EmployeeId, ct);
        }
        catch (NumberSequenceException ex)
        {
            return Fail(QuotationOutcome.Invalid, ex.Message);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Blokada oferty: równoległa konwersja i „Nowa wersja” serializują się na wierszu oferty.
            var entity = _db.Model.FindEntityType(typeof(SalesQuotationTable))!;
            await _db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM \"{entity.GetSchema()}\".\"{entity.GetTableName()}\" WHERE \"RecId\" = {{0}} FOR UPDATE",
                new object[] { quotation.RecId }, ct);
            var header = await _db.SalesQuotationTables.InCompany(cmd.DataAreaId).Include(q => q.SalesQuotationStatusNavigation)
                .SingleAsync(q => q.RecId == quotation.RecId, ct);
            existing = await ExistingAsync(quotation.RecId, ct);
            if (existing != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Existing(existing, version.RecId);
            }
            if (header.SalesQuotationStatusNavigation?.StatusCode != QuotationStatusCodes.Released)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(QuotationOutcome.Conflict, "Oferta została w międzyczasie otwarta do zmiany. Odśwież stronę.");
            }
            // Walidacja przed blokadą mogła widzieć wersję, którą w międzyczasie zastąpiła nowa wydana wersja (otwarcie
            // i wydanie też blokują wiersz oferty): pod blokadą sprawdzamy ponownie, że konwertujemy najnowszą wersję.
            var latestLocked = await _db.SalesQuotationVersions.AsNoTracking().Where(v => v.QuotationRecId == quotation.RecId).MaxAsync(v => v.VersionNo, ct);
            if (version.VersionNo != latestLocked)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(QuotationOutcome.Conflict, $"Wersja {version.VersionNo} została w międzyczasie zastąpiona wersją {latestLocked}. Konwertować można tylko najnowszą wydaną wersję. Odśwież stronę.");
            }

            var now = DateTime.UtcNow;
            var lines = version.Lines.OrderBy(l => l.LineNum).ToList();
            var order = new SalesOrder
            {
                DataAreaId = cmd.DataAreaId, SalesOrderId = number, SalesOrderStatus = draftStatus[0], OrderTypeId = cmd.OrderTypeId,
                Description = Truncate($"Z oferty {version.QuotationNumber} w.{version.VersionNo}", 50),
                CustId = version.CustId, ProjId = version.ProjectRecId, CurrencyCode = version.CurrencyRecId, PaymentTermsId = version.PaymentTermsId,
                SalesRepId = cmd.Actor.EmployeeId, CreatedDate = now, CreatedUser = cmd.Actor.EmployeeId,
                SourceQuotationRecId = quotation.RecId, SourceQuotationVersionRecId = version.RecId,
                TotalAmount = lines.Sum(l => l.LineAmount),
                SalesOrderLines = lines.Select(l => new SalesOrderLine
                {
                    LineNumber = l.LineNum, ItemId = l.ItemId, UnitId = l.UnitId, Description = l.Description,
                    Qty = l.Qty, QtyOrdered = l.Qty, SalesPrice = l.SalesPrice, DiscountPercentage = l.DiscountPercent, DiscountAmount = l.DiscountAmount, TotalLineAmount = l.LineAmount,
                    QuotationLineId = l.QuotationLineRecId, SourceQuotationVersionLineRecId = l.RecId,
                    CreatedDateTime = now, CreatedBy = cmd.Actor.EmployeeId
                }).ToList()
            };
            _db.SalesOrders.Add(order);
            await _db.SaveChangesAsync(ct);
            // Odnośnik zwrotny i stan Potwierdzona (POT); treść oferty pozostaje niezmienna (wersje są migawką).
            _db.SalesQuotationStatusChanges.Add(new SalesQuotationStatusChange
            {
                DataAreaId = cmd.DataAreaId, QuotationRecId = header.RecId, Action = SalesQuotationReleaseService.ActionConvert,
                VersionNo = version.VersionNo, FromStatus = header.SalesQuotationStatus, ToStatus = confirmedStatus[0],
                Reason = $"Zamówienie {number}", ActorAccount = cmd.Actor.Account, ActorEmployeeId = cmd.Actor.EmployeeId, ChangedDateTime = now
            });
            header.SalesQuotationStatus = confirmedStatus[0];
            header.SalesOrderId = order.RecId;
            header.ModifiedBy = cmd.Actor.EmployeeId;
            header.ModifiedDateTime = now;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(QuotationOutcome.Done, order.RecId, Array.Empty<string>());
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || ex is DbUpdateException { InnerException: PostgresException { SqlState: "23505" } })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await ExistingAsync(quotation.RecId, ct);
            return winner != null ? Existing(winner, version.RecId)
                : Fail(QuotationOutcome.Conflict, "Oferta została zmieniona przez inną osobę. Odśwież stronę.");
        }
    }

    private Task<SalesOrder?> ExistingAsync(long quotationId, CancellationToken ct)
        => _db.SalesOrders.AsNoTracking().FirstOrDefaultAsync(o => o.SourceQuotationRecId == quotationId, ct);

    /// <summary>Ta sama wersja: istniejący wynik (ponowienie). Inna wersja: jedna oferta nie daje drugiego zamówienia.</summary>
    private static ConvertQuotationResult Existing(SalesOrder order, long versionRecId)
        => order.SourceQuotationVersionRecId == versionRecId
            ? new(QuotationOutcome.Repeated, order.RecId, Array.Empty<string>())
            : new(QuotationOutcome.Conflict, order.RecId, new[] { $"Oferta ma już zamówienie {order.SalesOrderId} z innej wersji. Jedna oferta tworzy jedno zamówienie." });

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
