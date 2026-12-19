using Gr8B.Companies;
using Gr8B.Models;
using Gr8B.Services;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

public sealed record CopyQuotationCommand(string DataAreaId, long SourceQuotationId, Guid Token, QuotationActor Actor);

public sealed record CopyQuotationResult(QuotationOutcome Outcome, long? QuotationRecId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is QuotationOutcome.Done or QuotationOutcome.Repeated;
}

/// <summary>
/// US-012: „Kopiuj do nowej oferty” dla oferty wydanej (także po terminie ważności), potwierdzonej albo utraconej.
/// Nowa oferta robocza powstaje z ostatniej wydanej wersji (warunki i pozycje z migawki), z nowym numerem, dzisiejszą
/// datą i tą samą długością ważności. Źródło i jego wersje pozostają nietknięte, więc historia nie jest edytowana.
/// Ten sam token formularza zwraca istniejącą kopię (bezpieczne ponowienie, jak przy utworzeniu oferty).
/// </summary>
public sealed class SalesQuotationCopyService
{
    public const string DocumentType = "SalesQuotationCopy";
    private static readonly string[] CopyableStatuses = [QuotationStatusCodes.Released, QuotationStatusCodes.Confirmed, QuotationStatusCodes.Lost];

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly Func<DateOnly> _today;

    public SalesQuotationCopyService(AppDbContext db, INumberSequenceService numbers, Func<DateOnly>? today = null)
    {
        _db = db;
        _numbers = numbers;
        _today = today ?? (() => DateOnly.FromDateTime(DateTime.UtcNow));
    }

    private static CopyQuotationResult Fail(QuotationOutcome outcome, params string[] errors) => new(outcome, null, errors);

    public async Task<CopyQuotationResult> CopyAsync(CopyQuotationCommand cmd, CancellationToken ct = default)
    {
        if (cmd.Token == Guid.Empty)
            return Fail(QuotationOutcome.Invalid, "Formularz nie ma identyfikatora operacji. Odśwież stronę.");
        var operations = new DocumentCreateOperations(_db);
        var hash = DocumentCreateOperations.Hash("v1", cmd.SourceQuotationId);
        var done = await operations.FindAsync(cmd.DataAreaId, DocumentType, cmd.Actor.Account, cmd.Token, ct);
        if (done != null)
            return Completed(done, hash);

        if (!await _db.SalesQuotationTables.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(q => q.RecId == cmd.SourceQuotationId, ct))
            return Fail(QuotationOutcome.NotFound, "Oferta nie istnieje w tej spółce.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var claim = await operations.TryClaimAsync(cmd.DataAreaId, DocumentType, cmd.Actor.Account, cmd.Token, hash, ct);
        if (claim == null)
        {
            await tx.RollbackAsync(CancellationToken.None);
            done = await operations.FindAsync(cmd.DataAreaId, DocumentType, cmd.Actor.Account, cmd.Token, ct);
            return done != null ? Completed(done, hash) : Fail(QuotationOutcome.Conflict, "Kopiowanie trwa w innej sesji. Odśwież stronę.");
        }

        // Stan źródła i jego ostatnią wersję czytamy dopiero pod blokadą wiersza oferty, tej samej co „Nowa wersja”,
        // wydanie i konwersja: kopia powstaje z ostatniej wydanej wersji w chwili wykonania, a oferta w międzyczasie
        // otwarta do zmiany (szkic) jest odrzucana. Walidacja dotyczy dokładnie kopiowanej wersji.
        var entity = _db.Model.FindEntityType(typeof(SalesQuotationTable))!;
        await _db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM \"{entity.GetSchema()}\".\"{entity.GetTableName()}\" WHERE \"RecId\" = {{0}} FOR UPDATE",
            new object[] { cmd.SourceQuotationId }, ct);
        var source = await _db.SalesQuotationTables.AsNoTracking().InCompany(cmd.DataAreaId)
            .Include(q => q.SalesQuotationStatusNavigation)
            .SingleAsync(q => q.RecId == cmd.SourceQuotationId, ct);
        if (!CopyableStatuses.Contains(source.SalesQuotationStatusNavigation.StatusCode))
        {
            await tx.RollbackAsync(CancellationToken.None);
            return Fail(QuotationOutcome.Conflict, "Kopiować można ofertę wydaną, potwierdzoną albo utraconą. Szkic edytuj bezpośrednio.");
        }
        var version = await _db.SalesQuotationVersions.AsNoTracking().Include(v => v.Lines)
            .Where(v => v.QuotationRecId == source.RecId).OrderByDescending(v => v.VersionNo).FirstOrDefaultAsync(ct);
        if (version == null)
        {
            await tx.RollbackAsync(CancellationToken.None);
            return Fail(QuotationOutcome.Invalid, "Oferta nie ma wydanej wersji do skopiowania.");
        }

        // Nowe dokumenty wybierają tylko aktywne dane (TSK-016): wycofany klient, projekt lub towar blokuje kopię z opisem.
        var errors = new List<string>();
        if (!await _db.CustTables.InCompany(cmd.DataAreaId).AnyAsync(c => c.RecId == version.CustId && c.IsActive, ct))
            errors.Add($"Klient {version.CustAlias} jest wycofany; nowej oferty nie można dla niego utworzyć.");
        if (version.ProjectRecId != null && !await _db.ProjTables.InCompany(cmd.DataAreaId).AnyAsync(p => p.RecId == version.ProjectRecId && p.IsActive, ct))
            errors.Add("Projekt wersji nie jest aktywny; utwórz ofertę ręcznie z innym projektem.");
        var itemIds = version.Lines.Select(l => l.ItemId).Distinct().ToList();
        var activeItems = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => itemIds.Contains(i.RecId) && i.IsActive).Select(i => i.RecId).ToListAsync(ct);
        foreach (var line in version.Lines.Where(l => !activeItems.Contains(l.ItemId)).OrderBy(l => l.LineNum))
            errors.Add($"Pozycja {line.LineNum}: towar {line.ItemCode} jest wycofany.");
        var draft = await _db.SalesQuotationStatuses.AsNoTracking().Where(s => s.IsActive && s.IsDefault && s.StatusCode == QuotationStatusCodes.Draft)
            .Select(s => s.RecId).Take(2).ToListAsync(ct);
        if (draft.Count != 1)
            errors.Add($"Słownik statusów ofert wymaga jednego aktywnego, domyślnego stanu {QuotationStatusCodes.Draft}.");
        if (errors.Count > 0)
        {
            await tx.RollbackAsync(CancellationToken.None);
            return new(QuotationOutcome.Invalid, null, errors);
        }

        string number;
        try
        {
            number = await _numbers.GetNextNumberAsync("SQ", cmd.DataAreaId, cmd.Actor.EmployeeId);
        }
        catch (NumberSequenceException ex)
        {
            await tx.RollbackAsync(CancellationToken.None);
            return Fail(QuotationOutcome.Invalid, ex.Message);
        }

        var today = _today();
        var validity = Math.Max(0, version.ValidUntilDate.DayNumber - version.QuotationDate.DayNumber);
        var now = DateTime.UtcNow;
        var copy = new SalesQuotationTable
        {
            DataAreaId = cmd.DataAreaId, QuotationId = number, SalesQuotationStatus = draft[0], CopiedFromQuotationRecId = source.RecId,
            QuotationDate = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            ValidUntilDate = today.AddDays(validity).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            CustId = version.CustId, CurrencyCode = version.CurrencyRecId, PaymentTerms = version.PaymentTermsId,
            DeliveryTermsId = version.DeliveryTermsId, ProjectId = version.ProjectRecId, Notes = version.Notes,
            CreatedBy = cmd.Actor.EmployeeId, ModifiedBy = cmd.Actor.EmployeeId, CreatedDateTime = now, ModifiedDateTime = now
        };
        foreach (var l in version.Lines.OrderBy(l => l.LineNum))
            copy.SalesQuotationLines.Add(new SalesQuotationLine
            {
                DataAreaId = cmd.DataAreaId, LineNum = l.LineNum, ItemId = l.ItemId, Description = l.Description, SalesQty = l.Qty,
                UnitId = l.UnitId, SalesPrice = l.SalesPrice, LineDiscountPercent = l.DiscountPercent == 0m ? null : l.DiscountPercent,
                LineDiscountAmount = l.DiscountAmount == 0m ? null : l.DiscountAmount,
                // Kwota z tego samego wzoru co pozycja oferty (US-011): rabat procentowy, potem kwotowy z migawki.
                LineAmount = QuotationLineCalculator.Amount(l.Qty, l.SalesPrice, l.DiscountPercent, l.DiscountAmount),
                RequestedDate = l.RequestedDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), CreatedBy = cmd.Actor.EmployeeId, CreatedDateTime = now
            });
        _db.SalesQuotationTables.Add(copy);
        try
        {
            await _db.SaveChangesAsync(ct);
            await operations.CompleteAsync(claim.Value, copy.RecId, ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(QuotationOutcome.Conflict, "Nie udało się zapisać kopii oferty. Odśwież stronę i ponów.");
        }
        return new(QuotationOutcome.Done, copy.RecId, Array.Empty<string>());
    }

    private static CopyQuotationResult Completed(DocumentCreateOperation done, string hash) =>
        done.DocumentRecId != null && string.Equals(done.RequestHash, hash, StringComparison.Ordinal)
            ? new(QuotationOutcome.Repeated, done.DocumentRecId, Array.Empty<string>())
            : Fail(QuotationOutcome.Conflict, "Ten formularz utworzył już inną ofertę. Odśwież stronę.");
}
