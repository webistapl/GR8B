using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

/// <summary>Stabilne kody stanów oferty w słowniku SalesQuotationStatus (logika nie opiera się na RecId słownika).</summary>
public static class QuotationStatusCodes
{
    /// <summary>Utworzona / Draft: jedyny stan, w którym nagłówek i pozycje można edytować.</summary>
    public const string Draft = "ROB";

    /// <summary>Wydana / Sent: istnieje niezmienna wersja przeznaczona do przekazania klientowi.</summary>
    public const string Released = "WYD";

    /// <summary>Potwierdzona / Confirmed: wersja została przekonwertowana do zamówienia; treść i wersje są tylko do odczytu.</summary>
    public const string Confirmed = "POT";

    /// <summary>Utracona / Lost: klient nie przyjął oferty; bez konwersji i nowych wersji, tylko historia i kopia do nowej oferty.</summary>
    public const string Lost = "UTR";
}

public sealed record QuotationActor(long EmployeeId, string Account);

public sealed record ReleaseQuotationCommand(string DataAreaId, long QuotationId, uint Version, Guid RequestKey, QuotationActor Actor);

public enum QuotationOutcome { Done, Repeated, Invalid, Conflict, NotFound, Blocked }

public sealed record QuotationActionResult(QuotationOutcome Outcome, long? VersionRecId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is QuotationOutcome.Done or QuotationOutcome.Repeated;
}

/// <summary>
/// TSK-020 / US-010: wydanie wersji oferty, otwarcie kolejnej wersji roboczej i odnotowanie przekazania.
/// Wydanie w jednej transakcji utrwala migawkę warunków, pozycji, kwot, waluty i wersji profilu, zmienia stan na WYD
/// i dopisuje dziennik z wykonawcą i czasem. Odmowa (profil, dane, spółka, wersja) nie zostawia wersji ani wpisu.
/// </summary>
public sealed class SalesQuotationReleaseService
{
    public const string ActionRelease = "Release";
    public const string ActionNewRevision = "NewRevision";
    public const string ActionHandover = "Handover";
    public const string ActionConvert = "Convert";
    public const string ActionMarkLost = "MarkLost";

    private readonly AppDbContext _db;
    private readonly IFinanceProfileGate _gate;
    private readonly Func<DateOnly> _today;

    public SalesQuotationReleaseService(AppDbContext db, IFinanceProfileGate gate, Func<DateOnly>? today = null)
    {
        _db = db;
        _gate = gate;
        _today = today ?? (() => DateOnly.FromDateTime(DateTime.UtcNow));
    }

    private static QuotationActionResult Fail(QuotationOutcome outcome, params string[] errors) => new(outcome, null, errors);

    public async Task<QuotationActionResult> ReleaseAsync(ReleaseQuotationCommand cmd, CancellationToken ct = default)
    {
        var header = await _db.SalesQuotationTables.AsNoTracking().InCompany(cmd.DataAreaId)
            .Select(q => new { q.RecId, q.SalesQuotationStatus }).SingleOrDefaultAsync(q => q.RecId == cmd.QuotationId, ct);
        if (header == null)
            return Fail(QuotationOutcome.NotFound, "Oferta nie istnieje w tej spółce.");
        var repeated = await FindByKeyAsync(header.RecId, cmd.RequestKey, ct);
        if (repeated != null)
            return new(QuotationOutcome.Repeated, repeated.RecId, Array.Empty<string>());

        var (draft, released, statusError) = await StatusesAsync(ct);
        if (statusError != null)
            return Fail(QuotationOutcome.Invalid, statusError);
        if (header.SalesQuotationStatus != draft)
            return Fail(QuotationOutcome.Conflict, "Wydać można tylko ofertę roboczą. Aby zmienić wydaną treść, otwórz nową wersję.");

        var gate = await _gate.RejectionAsync(cmd.DataAreaId, ct);
        if (gate != null)
            return Fail(QuotationOutcome.Blocked, gate);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Blokada nagłówka: zapis pozycji aktualizuje nagłówek, więc czeka do końca wydania, a migawka jest spójna.
            await LockAsync(cmd.QuotationId, ct);
            // Ponowienie równoległe: żądanie z tym samym kluczem mogło zostać zatwierdzone, gdy to czekało na blokadę.
            // Klucz sprawdzamy pod blokadą przed stanem i wersją, więc zwracamy tę samą wersję zamiast konfliktu.
            var winner = await FindByKeyAsync(cmd.QuotationId, cmd.RequestKey, ct);
            if (winner != null)
                return await RollbackAsync(tx, new(QuotationOutcome.Repeated, winner.RecId, Array.Empty<string>()));
            var quotation = await _db.SalesQuotationTables.InCompany(cmd.DataAreaId)
                .Include(q => q.Cust).Include(q => q.CurrencyCodeNavigation)
                .Include(q => q.PaymentTermsNavigation).Include(q => q.DeliveryTerms)
                .SingleAsync(q => q.RecId == cmd.QuotationId, ct);
            if (quotation.SalesQuotationStatus != draft)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Oferta została w międzyczasie wydana lub zmieniona. Odśwież stronę."));
            if (quotation.Version != cmd.Version)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Oferta została zmieniona po otwarciu strony. Odśwież ją i sprawdź treść przed wydaniem."));

            var lines = await _db.SalesQuotationLines.AsNoTracking().InCompany(cmd.DataAreaId)
                .Where(l => l.QuotationId == quotation.RecId).OrderBy(l => l.LineNum).ToListAsync(ct);
            var itemIds = lines.Select(l => l.ItemId).Distinct().ToList();
            var items = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => itemIds.Contains(i.RecId))
                .Select(i => new { i.RecId, i.ItemId, i.ItemName, i.IsActive }).ToDictionaryAsync(i => i.RecId, ct);
            var unitIds = lines.Select(l => l.UnitId).Distinct().ToList();
            var units = await _db.UnitTables.AsNoTracking().Where(u => unitIds.Contains(u.RecId)).ToDictionaryAsync(u => u.RecId, ct);

            var errors = new List<string>();
            var customerError = await MasterDataReferences.CustomerErrorAsync(_db, cmd.DataAreaId, quotation.CustId, ct: ct);
            if (customerError != null) errors.Add(customerError);
            if (quotation.CurrencyCodeNavigation == null) errors.Add("Oferta wymaga waluty ze słownika.");
            var quotationDate = DateOnly.FromDateTime(quotation.QuotationDate);
            var validUntil = DateOnly.FromDateTime(quotation.ValidUntilDate);
            if (validUntil < quotationDate) errors.Add("Data ważności nie może być wcześniejsza niż data oferty.");
            else if (validUntil < _today()) errors.Add("Termin ważności oferty minął. Przedłuż ważność przed wydaniem wersji.");
            if (lines.Count == 0) errors.Add("Oferta wymaga co najmniej jednej pozycji.");
            foreach (var l in lines)
            {
                var label = $"Pozycja {l.LineNum}: ";
                if (!items.TryGetValue(l.ItemId, out var item) || !item.IsActive) errors.Add(label + "towar nie istnieje lub jest wycofany.");
                if (!units.ContainsKey(l.UnitId)) errors.Add(label + "jednostka nie istnieje.");
                if (l.SalesQty <= 0) errors.Add(label + "ilość musi być dodatnia.");
                if (l.SalesPrice < 0) errors.Add(label + "cena nie może być ujemna.");
                var pct = l.LineDiscountPercent ?? 0m;
                if (pct is < 0 or > 100) errors.Add(label + "rabat musi mieścić się w przedziale 0-100%.");
                else if ((l.LineDiscountAmount ?? 0m) < 0
                         || !Pricing.DocumentLineAmounts.TryNet(Pricing.DocumentLineAmounts.Quotation(), l.SalesQty, l.SalesPrice, pct, l.LineDiscountAmount ?? 0m, out var net, out _)
                         || l.LineAmount != net)
                    errors.Add(label + "kwota nie zgadza się z ilością, ceną i rabatem. Zapisz pozycję ponownie.");
            }
            if (errors.Count > 0)
                return await RollbackAsync(tx, new(QuotationOutcome.Invalid, null, errors));

            var now = DateTime.UtcNow;
            var last = await _db.SalesQuotationVersions.AsNoTracking().Where(v => v.QuotationRecId == quotation.RecId)
                .MaxAsync(v => (int?)v.VersionNo, ct) ?? 0;
            var version = new SalesQuotationVersion
            {
                DataAreaId = cmd.DataAreaId, QuotationRecId = quotation.RecId, VersionNo = last + 1, RequestKey = cmd.RequestKey,
                ReleasedDateTime = now, ReleasedByEmployeeId = cmd.Actor.EmployeeId, ReleasedByAccount = cmd.Actor.Account,
                ProfileVersion = _gate.ProfileVersion, QuotationNumber = quotation.QuotationId,
                QuotationDate = quotationDate, ValidUntilDate = validUntil,
                CustId = quotation.CustId, CustAlias = quotation.Cust.CustAlias, CustName = quotation.Cust.CustName,
                CurrencyRecId = quotation.CurrencyCode, CurrencyCode = quotation.CurrencyCodeNavigation!.CurrencyCode,
                PaymentTermsId = quotation.PaymentTerms, PaymentTermsName = quotation.PaymentTermsNavigation?.Name,
                DeliveryTermsId = quotation.DeliveryTermsId, DeliveryTermsName = quotation.DeliveryTerms?.Name ?? quotation.DeliveryTerms?.DeliveryTermCode,
                ProjectRecId = quotation.ProjectId, Notes = quotation.Notes, TotalAmount = lines.Sum(l => l.LineAmount),
                Lines = lines.Select(l => new SalesQuotationVersionLine
                {
                    QuotationLineRecId = l.RecId, LineNum = l.LineNum, ItemId = l.ItemId, ItemCode = items[l.ItemId].ItemId,
                    ItemName = items[l.ItemId].ItemName ?? items[l.ItemId].ItemId, Description = l.Description,
                    UnitId = l.UnitId, UnitCode = units[l.UnitId].UnitId, Qty = l.SalesQty, SalesPrice = l.SalesPrice,
                    DiscountPercent = l.LineDiscountPercent ?? 0m, DiscountAmount = l.LineDiscountAmount ?? 0m, LineAmount = l.LineAmount,
                    RequestedDate = l.RequestedDate == null ? null : DateOnly.FromDateTime(l.RequestedDate.Value)
                }).ToList()
            };
            _db.SalesQuotationVersions.Add(version);
            _db.SalesQuotationStatusChanges.Add(Log(quotation, ActionRelease, version.VersionNo, draft, released, null, cmd.Actor, now));

            _db.Entry(quotation).Property(q => q.Version).OriginalValue = cmd.Version;
            quotation.SalesQuotationStatus = released;
            quotation.ModifiedBy = cmd.Actor.EmployeeId;
            quotation.ModifiedDateTime = now;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(QuotationOutcome.Done, version.RecId, Array.Empty<string>());
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || ex is DbUpdateException { InnerException: PostgresException { SqlState: "23505" } })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var stored = await FindByKeyAsync(cmd.QuotationId, cmd.RequestKey, ct);
            return stored != null
                ? new(QuotationOutcome.Repeated, stored.RecId, Array.Empty<string>())
                : Fail(QuotationOutcome.Conflict, "Oferta została zmieniona lub wydana przez inną osobę. Odśwież stronę.");
        }
    }

    /// <summary>
    /// „Nowa wersja”: wydana oferta wraca do stanu roboczego. Wydane wersje i ich treść pozostają bez zmian; kolejne wydanie
    /// utworzy wersję o następnym numerze. Oferta przekonwertowana do zamówienia nie może zostać otwarta.
    /// </summary>
    public async Task<QuotationActionResult> NewRevisionAsync(string dataAreaId, long quotationId, uint version, string? reason, QuotationActor actor, CancellationToken ct = default)
    {
        var (draft, released, statusError) = await StatusesAsync(ct);
        if (statusError != null)
            return Fail(QuotationOutcome.Invalid, statusError);
        if (reason?.Trim().Length > 500)
            return Fail(QuotationOutcome.Invalid, "Powód może mieć najwyżej 500 znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var quotation = await _db.SalesQuotationTables.InCompany(dataAreaId).SingleOrDefaultAsync(q => q.RecId == quotationId, ct);
            if (quotation == null)
                return await RollbackAsync(tx, Fail(QuotationOutcome.NotFound, "Oferta nie istnieje w tej spółce."));
            await LockAsync(quotationId, ct);
            await _db.Entry(quotation).ReloadAsync(ct);
            if (quotation.SalesQuotationStatus != released)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Nową wersję można otworzyć tylko dla wydanej oferty."));
            if (quotation.SalesOrderId != null)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Oferta ma już zamówienie; zmiana wymaga nowej oferty."));
            if (quotation.Version != version)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Oferta została zmieniona po otwarciu strony. Odśwież ją."));

            var last = await _db.SalesQuotationVersions.AsNoTracking().Where(v => v.QuotationRecId == quotationId)
                .MaxAsync(v => (int?)v.VersionNo, ct);
            if (last == null)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Invalid, "Stan oferty jest niespójny z dziennikiem wersji."));
            var now = DateTime.UtcNow;
            _db.SalesQuotationStatusChanges.Add(Log(quotation, ActionNewRevision, last.Value, released, draft, reason, actor, now));
            _db.Entry(quotation).Property(q => q.Version).OriginalValue = version;
            quotation.SalesQuotationStatus = draft;
            quotation.ModifiedBy = actor.EmployeeId;
            quotation.ModifiedDateTime = now;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(QuotationOutcome.Done, null, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(QuotationOutcome.Conflict, "Oferta została zmieniona przez inną osobę. Odśwież stronę.");
        }
    }

    /// <summary>
    /// US-012: „Oznacz utratę” wydanej oferty bez zamówienia. Wymaga powodu; stan UTR wyklucza konwersję i nowe wersje,
    /// a wydane wersje i dziennik pozostają bez zmian. Dalsza sprzedaż wymaga kopii do nowej oferty.
    /// </summary>
    public async Task<QuotationActionResult> MarkLostAsync(string dataAreaId, long quotationId, uint version, string? reason, QuotationActor actor, CancellationToken ct = default)
    {
        var (_, released, statusError) = await StatusesAsync(ct);
        if (statusError != null)
            return Fail(QuotationOutcome.Invalid, statusError);
        var lost = await _db.SalesQuotationStatuses.AsNoTracking().Where(s => s.IsActive && s.StatusCode == QuotationStatusCodes.Lost)
            .Select(s => s.RecId).Take(2).ToListAsync(ct);
        if (lost.Count != 1)
            return Fail(QuotationOutcome.Invalid, $"Słownik statusów ofert wymaga dokładnie jednego aktywnego stanu {QuotationStatusCodes.Lost}.");
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return Fail(QuotationOutcome.Invalid, "Podaj powód utraty oferty.");
        if (trimmed.Length > 500)
            return Fail(QuotationOutcome.Invalid, "Powód może mieć najwyżej 500 znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var quotation = await _db.SalesQuotationTables.InCompany(dataAreaId).SingleOrDefaultAsync(q => q.RecId == quotationId, ct);
            if (quotation == null)
                return await RollbackAsync(tx, Fail(QuotationOutcome.NotFound, "Oferta nie istnieje w tej spółce."));
            await LockAsync(quotationId, ct);
            await _db.Entry(quotation).ReloadAsync(ct);
            if (quotation.SalesQuotationStatus != released || quotation.SalesOrderId != null)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Utratę można oznaczyć tylko dla wydanej oferty bez zamówienia."));
            if (quotation.Version != version)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, "Oferta została zmieniona po otwarciu strony. Odśwież ją."));
            var last = await _db.SalesQuotationVersions.AsNoTracking().Where(v => v.QuotationRecId == quotationId).MaxAsync(v => (int?)v.VersionNo, ct);
            if (last == null)
                return await RollbackAsync(tx, Fail(QuotationOutcome.Invalid, "Stan oferty jest niespójny z dziennikiem wersji."));

            var now = DateTime.UtcNow;
            _db.SalesQuotationStatusChanges.Add(Log(quotation, ActionMarkLost, last.Value, released, lost[0], trimmed, actor, now));
            _db.Entry(quotation).Property(q => q.Version).OriginalValue = version;
            quotation.SalesQuotationStatus = lost[0];
            quotation.ModifiedBy = actor.EmployeeId;
            quotation.ModifiedDateTime = now;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(QuotationOutcome.Done, null, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(QuotationOutcome.Conflict, "Oferta została zmieniona przez inną osobę. Odśwież stronę.");
        }
    }

    /// <summary>
    /// Odnotowanie przekazania wydanej wersji klientowi: data biznesowa i kanał. Jednokrotne (warunkowa aktualizacja),
    /// nie zmienia treści wersji ani stanu oferty.
    /// </summary>
    public async Task<QuotationActionResult> RecordHandoverAsync(string dataAreaId, long quotationId, long versionRecId, DateOnly? date, string? channel, QuotationActor actor, CancellationToken ct = default)
    {
        var version = await _db.SalesQuotationVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.RecId == versionRecId && v.QuotationRecId == quotationId && v.DataAreaId == dataAreaId, ct);
        if (version == null)
            return Fail(QuotationOutcome.NotFound, "Wersja oferty nie istnieje w tej spółce.");
        var errors = new List<string>();
        var trimmed = channel?.Trim();
        if (string.IsNullOrEmpty(trimmed)) errors.Add("Podaj kanał przekazania (np. e-mail, osobiście, platforma zakupowa).");
        else if (trimmed.Length > 100) errors.Add("Kanał przekazania może mieć najwyżej 100 znaków.");
        if (date == null) errors.Add("Podaj datę przekazania.");
        else if (date > _today()) errors.Add("Data przekazania nie może być z przyszłości.");
        else if (date < DateOnly.FromDateTime(version.ReleasedDateTime)) errors.Add("Data przekazania nie może być wcześniejsza niż wydanie wersji.");
        if (errors.Count > 0)
            return new(QuotationOutcome.Invalid, null, errors);
        if (version.HandoverDate != null)
            return Fail(QuotationOutcome.Conflict, $"Przekazanie wersji {version.VersionNo} jest już odnotowane.");

        var quotation = await _db.SalesQuotationTables.AsNoTracking().InCompany(dataAreaId).SingleAsync(q => q.RecId == quotationId, ct);
        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var updated = await _db.SalesQuotationVersions
            .Where(v => v.RecId == versionRecId && v.HandoverDate == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(v => v.HandoverDate, date)
                .SetProperty(v => v.HandoverChannel, trimmed)
                .SetProperty(v => v.HandoverRecordedDateTime, now)
                .SetProperty(v => v.HandoverRecordedByEmployeeId, actor.EmployeeId)
                .SetProperty(v => v.HandoverRecordedByAccount, actor.Account), ct);
        if (updated == 0)
            return await RollbackAsync(tx, Fail(QuotationOutcome.Conflict, $"Przekazanie wersji {version.VersionNo} zostało już odnotowane."));
        _db.SalesQuotationStatusChanges.Add(Log(quotation, ActionHandover, version.VersionNo, quotation.SalesQuotationStatus,
            quotation.SalesQuotationStatus, trimmed, actor, now));
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(QuotationOutcome.Done, version.RecId, Array.Empty<string>());
    }

    private static SalesQuotationStatusChange Log(SalesQuotationTable q, string action, int versionNo, long from, long to, string? reason, QuotationActor actor, DateTime now) => new()
    {
        DataAreaId = q.DataAreaId, QuotationRecId = q.RecId, Action = action, VersionNo = versionNo, FromStatus = from, ToStatus = to,
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(), ActorAccount = actor.Account, ActorEmployeeId = actor.EmployeeId,
        ChangedDateTime = now
    };

    private async Task<(long Draft, long Released, string? Error)> StatusesAsync(CancellationToken ct)
    {
        var codes = await _db.SalesQuotationStatuses.AsNoTracking()
            .Where(s => s.IsActive && (s.StatusCode == QuotationStatusCodes.Draft || s.StatusCode == QuotationStatusCodes.Released))
            .Select(s => new { s.RecId, s.StatusCode }).ToListAsync(ct);
        var draft = codes.Where(s => s.StatusCode == QuotationStatusCodes.Draft).Select(s => s.RecId).ToList();
        var released = codes.Where(s => s.StatusCode == QuotationStatusCodes.Released).Select(s => s.RecId).ToList();
        return draft.Count == 1 && released.Count == 1
            ? (draft[0], released[0], null)
            : (0, 0, $"Słownik statusów ofert wymaga dokładnie jednego aktywnego stanu {QuotationStatusCodes.Draft} i jednego {QuotationStatusCodes.Released}.");
    }

    private Task<SalesQuotationVersion?> FindByKeyAsync(long quotationId, Guid key, CancellationToken ct)
        => _db.SalesQuotationVersions.AsNoTracking().FirstOrDefaultAsync(v => v.QuotationRecId == quotationId && v.RequestKey == key, ct);

    private async Task LockAsync(long quotationId, CancellationToken ct)
    {
        var entity = _db.Model.FindEntityType(typeof(SalesQuotationTable))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await _db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} FOR UPDATE", new object[] { quotationId }, ct);
    }

    private static async Task<QuotationActionResult> RollbackAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx, QuotationActionResult result)
    {
        await tx.RollbackAsync(CancellationToken.None);
        return result;
    }
}
