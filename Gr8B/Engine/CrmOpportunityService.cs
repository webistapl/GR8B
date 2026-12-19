using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>Dane edytowalne szansy; autor, spółka, etap, wynik i znaczniki nie pochodzą z formularza.</summary>
public sealed class OpportunityInput
{
    public string? Title { get; set; }
    public long CustId { get; set; }
    public long? ContactPersonRecId { get; set; }
    public long ResponsibleId { get; set; }
    public string? Source { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public decimal? EstRevenue { get; set; }
    public long? CurrencyId { get; set; }
    public int? Probability { get; set; }
    /// <summary>Etap początkowy (tylko przy tworzeniu).</summary>
    public long StageId { get; set; }
}

public enum OpportunityFailure { None, NotFound, Invalid, Closed, Conflict }

public sealed record OpportunityResult(OpportunityFailure Failure, IReadOnlyDictionary<string, string> Errors, long RecId = 0)
{
    public bool Succeeded => Failure == OpportunityFailure.None;
    public static OpportunityResult Ok(long id) => new(OpportunityFailure.None, new Dictionary<string, string>(), id);
    public static OpportunityResult Fail(OpportunityFailure failure, string field, string message)
        => new(failure, new Dictionary<string, string> { [field] = message });
    public static OpportunityResult Invalid(Dictionary<string, string> errors) => new(OpportunityFailure.Invalid, errors);
}

/// <summary>
/// Proces szansy sprzedaży (TSK-017): jedna kanoniczna szansa z etapem oddzielonym od wyniku. Serwis egzekwuje
/// spółkę, powiązania klient-kontakt, stan szansy i token wersji; każda zmiana etapu zapisuje wiersz historii
/// w tej samej transakcji. Wynik „Wygrana” nie jest ustawiany ręcznie: wynika z potwierdzenia zamówienia (osobne zadania).
/// </summary>
public interface ICrmOpportunityService
{
    Task<OpportunityResult> CreateAsync(OpportunityInput input, CancellationToken ct = default);
    Task<OpportunityResult> UpdateAsync(long id, uint version, OpportunityInput input, CancellationToken ct = default);
    Task<OpportunityResult> ChangeStageAsync(long id, uint version, long toStageId, CancellationToken ct = default);
    Task<OpportunityResult> CloseAsync(long id, uint version, string outcome, string? reason, DateOnly closedDate, CancellationToken ct = default);
}

public sealed class CrmOpportunityService : ICrmOpportunityService
{
    public const string ConflictMessage = "Szansa została zmieniona przez inną osobę. Odśwież stronę i ponów zmianę.";
    public const int MaxReasonLength = 500;

    private readonly AppDbContext _db;
    private readonly ICompanyContext _company;
    private readonly IUserContextService _user;

    public CrmOpportunityService(AppDbContext db, ICompanyContext company, IUserContextService user)
    {
        _db = db;
        _company = company;
        _user = user;
    }

    public async Task<OpportunityResult> CreateAsync(OpportunityInput input, CancellationToken ct = default)
    {
        var company = await _company.CodeAsync(ct);
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        var errors = await ValidateAsync(company, input, null, ct);
        if (!await ActiveStageExistsAsync(company, input.StageId, ct))
            errors[nameof(OpportunityInput.StageId)] = "Wybierz aktywny etap szansy bieżącej spółki.";
        if (errors.Count > 0) return OpportunityResult.Invalid(errors);

        var now = DateTime.UtcNow;
        var opportunity = new CrmOpportunityTable
        {
            DataAreaId = company, StageId = input.StageId, Outcome = OpportunityOutcome.Open,
            CreatedDateTime = now, CreatedBy = employee
        };
        Apply(opportunity, input);
        opportunity.StageHistory.Add(new CrmOpportunityStageHistory
        {
            DataAreaId = company, FromStageId = null, ToStageId = input.StageId, ChangedDateTime = now, ChangedBy = employee
        });
        _db.CrmOpportunityTables.Add(opportunity);
        await _db.SaveChangesAsync(ct); // szansa i pierwszy wiersz historii w jednej transakcji
        return OpportunityResult.Ok(opportunity.RecId);
    }

    public async Task<OpportunityResult> UpdateAsync(long id, uint version, OpportunityInput input, CancellationToken ct = default)
    {
        var company = await _company.CodeAsync(ct);
        if (!await Own(company).AnyAsync(o => o.RecId == id, ct)) return NotFound();
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // Review P1: zmiana klienta sprawdza oferty szansy pod blokadą jej wiersza, wspólną z powiązaniem oferty.
        await OpportunityLocks.LockAsync(_db, company, id, ct);
        var opportunity = await Own(company).SingleAsync(o => o.RecId == id, ct);
        if (!opportunity.IsOpen) return ClosedFailure();
        var errors = await ValidateAsync(company, input, opportunity, ct);
        if (errors.Count > 0) return OpportunityResult.Invalid(errors);

        _db.Entry(opportunity).Property(o => o.Version).OriginalValue = version;
        Apply(opportunity, input);
        opportunity.ModifiedDateTime = DateTime.UtcNow;
        opportunity.ModifiedBy = employee;
        return await SaveAsync(opportunity.RecId, ct, tx);
    }

    public async Task<OpportunityResult> ChangeStageAsync(long id, uint version, long toStageId, CancellationToken ct = default)
    {
        var company = await _company.CodeAsync(ct);
        var opportunity = await Own(company).FirstOrDefaultAsync(o => o.RecId == id, ct);
        if (opportunity == null) return NotFound();
        if (!opportunity.IsOpen) return ClosedFailure();
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        if (toStageId == opportunity.StageId)
            return OpportunityResult.Fail(OpportunityFailure.Invalid, nameof(OpportunityInput.StageId), "Szansa jest już na wybranym etapie.");
        if (!await ActiveStageExistsAsync(company, toStageId, ct))
            return OpportunityResult.Fail(OpportunityFailure.Invalid, nameof(OpportunityInput.StageId), "Wybierz aktywny etap szansy bieżącej spółki.");

        var now = DateTime.UtcNow;
        _db.Entry(opportunity).Property(o => o.Version).OriginalValue = version;
        _db.CrmOpportunityStageHistories.Add(new CrmOpportunityStageHistory
        {
            DataAreaId = company, OpportunityId = opportunity.RecId, FromStageId = opportunity.StageId, ToStageId = toStageId,
            ChangedDateTime = now, ChangedBy = employee
        });
        opportunity.StageId = toStageId;
        opportunity.ModifiedDateTime = now;
        opportunity.ModifiedBy = employee;
        return await SaveAsync(opportunity.RecId, ct);
    }

    public async Task<OpportunityResult> CloseAsync(long id, uint version, string outcome, string? reason, DateOnly closedDate, CancellationToken ct = default)
    {
        // Wygrana wynika z potwierdzenia zamówienia z oferty szansy (osobne zadania); ręcznie zamykamy przegraną lub anulowaniem.
        if (outcome != OpportunityOutcome.Lost && outcome != OpportunityOutcome.Cancelled)
            return OpportunityResult.Fail(OpportunityFailure.Invalid, nameof(outcome), "Szansę można ręcznie zamknąć jako przegraną lub anulowaną.");
        var errors = new Dictionary<string, string>();
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason)) errors["reason"] = "Podaj powód zamknięcia.";
        else if (reason.Length > MaxReasonLength) errors["reason"] = $"Powód może mieć najwyżej {MaxReasonLength} znaków.";
        if (closedDate > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)))
            errors["closedDate"] = "Data zamknięcia nie może być z przyszłości.";
        if (errors.Count > 0) return OpportunityResult.Invalid(errors);

        var company = await _company.CodeAsync(ct);
        if (!await Own(company).AnyAsync(o => o.RecId == id, ct)) return NotFound();
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // Review P1: zamknięcie i powiązanie nowej oferty serializują się na wierszu szansy.
        await OpportunityLocks.LockAsync(_db, company, id, ct);
        var opportunity = await Own(company).SingleAsync(o => o.RecId == id, ct);
        if (!opportunity.IsOpen) return ClosedFailure();

        _db.Entry(opportunity).Property(o => o.Version).OriginalValue = version;
        opportunity.Outcome = outcome;
        opportunity.CloseReason = reason;
        opportunity.ClosedDate = closedDate;
        opportunity.ClosedBy = employee;
        opportunity.ModifiedDateTime = DateTime.UtcNow;
        opportunity.ModifiedBy = employee;
        return await SaveAsync(opportunity.RecId, ct, tx);
    }

    private IQueryable<CrmOpportunityTable> Own(string company) => _db.CrmOpportunityTables.InCompany(company);

    /// <summary>Etap ze słownika bieżącej spółki; etap innej spółki traktujemy jak nieistniejący.</summary>
    private Task<bool> ActiveStageExistsAsync(string company, long stageId, CancellationToken ct)
        => _db.CrmOpportunityStageTables.InCompany(company).AnyAsync(s => s.RecId == stageId && s.IsActive, ct);

    private static OpportunityResult NotFound() => OpportunityResult.Fail(OpportunityFailure.NotFound, string.Empty, "Nie znaleziono szansy.");

    private static OpportunityResult ClosedFailure()
        => OpportunityResult.Fail(OpportunityFailure.Closed, string.Empty, "Szansa jest zamknięta i nie można jej zmieniać.");

    private async Task<OpportunityResult> SaveAsync(long id, CancellationToken ct, Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);
            return OpportunityResult.Ok(id);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return OpportunityResult.Fail(OpportunityFailure.Conflict, string.Empty, ConflictMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { ConstraintName: "FK_SalesQuotationTable_OpportunityCustomer" })
        {
            // Oferta szansy zapisana z pominięciem blokady: baza nie pozwala zmienić klienta szansy.
            _db.ChangeTracker.Clear();
            return OpportunityResult.Fail(OpportunityFailure.Invalid, nameof(OpportunityInput.CustId), "Szansa ma oferty, więc nie można zmienić jej klienta.");
        }
    }

    private static void Apply(CrmOpportunityTable target, OpportunityInput input)
    {
        target.Title = input.Title!.Trim();
        target.CustId = input.CustId;
        target.ContactPersonRecId = input.ContactPersonRecId;
        target.ResponsibleId = input.ResponsibleId;
        target.Source = string.IsNullOrWhiteSpace(input.Source) ? null : input.Source.Trim();
        target.ExpectedCloseDate = input.ExpectedCloseDate;
        target.EstRevenue = input.EstRevenue;
        target.CurrencyId = input.CurrencyId;
        target.Probability = input.Probability;
    }

    /// <summary>Klient i kontakt w bieżącej spółce (kontakt klienta szansy), aktywny pracownik, waluta przy kwocie.</summary>
    private async Task<Dictionary<string, string>> ValidateAsync(string company, OpportunityInput input, CrmOpportunityTable? existing, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(input.Title)) errors[nameof(OpportunityInput.Title)] = "Podaj temat szansy.";
        else if (input.Title.Trim().Length > 200) errors[nameof(OpportunityInput.Title)] = "Temat może mieć najwyżej 200 znaków.";
        if (input.Source != null && input.Source.Trim().Length > 100) errors[nameof(OpportunityInput.Source)] = "Źródło może mieć najwyżej 100 znaków.";

        var customerOk = input.CustId > 0 && await _db.CustTables.InCompany(company)
            .AnyAsync(c => c.RecId == input.CustId && (c.IsActive || (existing != null && existing.CustId == c.RecId)), ct);
        if (!customerOk) errors[nameof(OpportunityInput.CustId)] = "Wybierz klienta lub potencjalnego klienta bieżącej spółki.";
        // TSK-017: oferty szansy dotyczą jej klienta, więc klienta szansy z ofertami nie można zmienić.
        else if (existing != null && existing.CustId != input.CustId
            && await _db.SalesQuotationTables.InCompany(company).AnyAsync(q => q.OpportunityId == existing.RecId, ct))
            errors[nameof(OpportunityInput.CustId)] = "Szansa ma oferty, więc nie można zmienić jej klienta.";

        if (input.ContactPersonRecId != null)
        {
            var contactOk = customerOk && await _db.CrmContactPeople.InCompany(company).AnyAsync(c =>
                c.RecId == input.ContactPersonRecId && c.CustAccount == input.CustId
                && (c.IsActive || (existing != null && existing.ContactPersonRecId == c.RecId)), ct);
            if (!contactOk) errors[nameof(OpportunityInput.ContactPersonRecId)] = "Wybierz kontakt wskazanego klienta.";
        }

        var employeeOk = input.ResponsibleId > 0 && await _db.Employees.AnyAsync(e => e.RecId == input.ResponsibleId, ct);
        if (!employeeOk) errors[nameof(OpportunityInput.ResponsibleId)] = "Wybierz osobę odpowiedzialną.";

        if (input.EstRevenue is < 0) errors[nameof(OpportunityInput.EstRevenue)] = "Kwota nie może być ujemna.";
        else if (input.EstRevenue is { } amount && decimal.Round(amount, 2) != amount) errors[nameof(OpportunityInput.EstRevenue)] = "Kwota może mieć najwyżej dwa miejsca po przecinku.";
        if (input.EstRevenue != null && input.CurrencyId == null) errors[nameof(OpportunityInput.CurrencyId)] = "Podaj walutę kwoty.";
        else if (input.CurrencyId != null && !await _db.CurrencyTables.AnyAsync(c => c.RecId == input.CurrencyId && c.IsActive, ct))
            errors[nameof(OpportunityInput.CurrencyId)] = "Wybierz aktywną walutę.";
        if (input.Probability is < 0 or > 100) errors[nameof(OpportunityInput.Probability)] = "Prawdopodobieństwo musi mieścić się w zakresie 0-100.";
        return errors;
    }
}
