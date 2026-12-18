using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>Wejście formularza aktywności CRM: bez statusu, zamknięcia, autorstwa i wersji ustawianych przez serwer.</summary>
public sealed class ActivityInput
{
    public long CustId { get; set; }
    public long? OpportunityId { get; set; }
    public long? ContactPersonRecId { get; set; }
    public long ActivityTypeId { get; set; }
    public string? Subject { get; set; }
    public string? Description { get; set; }
    public DateTime? ActivityDate { get; set; }
    public long OwnerId { get; set; }
}

public enum ActivityFailure { None, NotFound, Invalid, Closed, Conflict }

public sealed record ActivityResult(ActivityFailure Failure, IReadOnlyDictionary<string, string> Errors, long RecId = 0)
{
    public bool Succeeded => Failure == ActivityFailure.None;
    public static ActivityResult Ok(long id) => new(ActivityFailure.None, new Dictionary<string, string>(), id);
    public static ActivityResult Fail(ActivityFailure failure, string field, string message)
        => new(failure, new Dictionary<string, string> { [field] = message });
    public static ActivityResult Invalid(Dictionary<string, string> errors) => new(ActivityFailure.Invalid, errors);
}

public interface ICrmActivityService
{
    Task<ActivityResult> CreateAsync(ActivityInput input, CancellationToken ct = default);
    Task<ActivityResult> UpdateAsync(long id, uint version, ActivityInput input, CancellationToken ct = default);
    Task<ActivityResult> StartAsync(long id, uint version, CancellationToken ct = default);
    Task<ActivityResult> CompleteAsync(long id, uint version, string? result, DateOnly closedDate, CancellationToken ct = default);
    Task<ActivityResult> CancelAsync(long id, uint version, string? reason, DateOnly closedDate, CancellationToken ct = default);
}

/// <summary>
/// Cykl aktywności CRM (TSK-018): Planowana → W toku → Zakończona, anulowanie z obowiązkowym powodem.
/// Klient, kontakt klienta i szansa muszą należeć do bieżącej spółki, a szansa do tego samego klienta.
/// Stany końcowe są niezmienne; wersja z formularza chroni przed utratą aktualizacji.
/// </summary>
public sealed class CrmActivityService : ICrmActivityService
{
    public const string ConflictMessage = "Aktywność została zmieniona przez inną osobę. Odśwież stronę i ponów zmianę.";
    public const int MaxReasonLength = 500;

    private readonly AppDbContext _db;
    private readonly ICompanyContext _company;
    private readonly IUserContextService _user;

    public CrmActivityService(AppDbContext db, ICompanyContext company, IUserContextService user)
    {
        _db = db;
        _company = company;
        _user = user;
    }

    public async Task<ActivityResult> CreateAsync(ActivityInput input, CancellationToken ct = default)
    {
        var company = await _company.CodeAsync(ct);
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        var errors = await ValidateAsync(company, input, null, ct);
        if (errors.Count > 0) return ActivityResult.Invalid(errors);

        var activity = new CrmActivityTable
        {
            DataAreaId = company, Status = ActivityStatus.Planned, CreatedDateTime = DateTime.UtcNow, CreatedBy = employee
        };
        Apply(activity, input);
        _db.CrmActivityTables.Add(activity);
        await _db.SaveChangesAsync(ct);
        return ActivityResult.Ok(activity.RecId);
    }

    public async Task<ActivityResult> UpdateAsync(long id, uint version, ActivityInput input, CancellationToken ct = default)
    {
        var company = await _company.CodeAsync(ct);
        var activity = await Own(company).FirstOrDefaultAsync(a => a.RecId == id, ct);
        if (activity == null) return NotFound();
        if (!ActivityStatus.IsOpen(activity.Status)) return ClosedFailure();
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        var errors = await ValidateAsync(company, input, activity, ct);
        if (errors.Count > 0) return ActivityResult.Invalid(errors);

        _db.Entry(activity).Property(a => a.Version).OriginalValue = version;
        Apply(activity, input);
        Touch(activity, employee);
        return await SaveAsync(activity.RecId, ct);
    }

    public async Task<ActivityResult> StartAsync(long id, uint version, CancellationToken ct = default)
    {
        var company = await _company.CodeAsync(ct);
        var activity = await Own(company).FirstOrDefaultAsync(a => a.RecId == id, ct);
        if (activity == null) return NotFound();
        if (activity.Status != ActivityStatus.Planned)
            return ActivityResult.Fail(ActivityFailure.Invalid, "status", "Rozpocząć można tylko aktywność planowaną.");
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        _db.Entry(activity).Property(a => a.Version).OriginalValue = version;
        activity.Status = ActivityStatus.InProgress;
        Touch(activity, employee);
        return await SaveAsync(activity.RecId, ct);
    }

    public Task<ActivityResult> CompleteAsync(long id, uint version, string? result, DateOnly closedDate, CancellationToken ct = default)
        => CloseAsync(id, version, ActivityStatus.Done, result, closedDate, reasonRequired: false, ct);

    public Task<ActivityResult> CancelAsync(long id, uint version, string? reason, DateOnly closedDate, CancellationToken ct = default)
        => CloseAsync(id, version, ActivityStatus.Cancelled, reason, closedDate, reasonRequired: true, ct);

    private async Task<ActivityResult> CloseAsync(long id, uint version, string status, string? reason, DateOnly closedDate, bool reasonRequired, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason)) reason = null;
        if (reasonRequired && reason == null) errors["reason"] = "Podaj powód anulowania.";
        else if (reason is { Length: > MaxReasonLength }) errors["reason"] = $"Tekst może mieć najwyżej {MaxReasonLength} znaków.";
        if (closedDate > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))) errors["closedDate"] = "Data zamknięcia nie może być z przyszłości.";
        if (errors.Count > 0) return ActivityResult.Invalid(errors);

        var company = await _company.CodeAsync(ct);
        var activity = await Own(company).FirstOrDefaultAsync(a => a.RecId == id, ct);
        if (activity == null) return NotFound();
        if (!ActivityStatus.IsOpen(activity.Status)) return ClosedFailure();
        var employee = await _user.RequireEmployeeRecIdAsync(ct);

        _db.Entry(activity).Property(a => a.Version).OriginalValue = version;
        activity.Status = status;
        activity.CloseReason = reason;
        activity.ClosedDate = closedDate.ToDateTime(TimeOnly.MinValue);
        activity.ClosedBy = employee;
        Touch(activity, employee);
        return await SaveAsync(activity.RecId, ct);
    }

    private IQueryable<CrmActivityTable> Own(string company) => _db.CrmActivityTables.InCompany(company);

    private static ActivityResult NotFound() => ActivityResult.Fail(ActivityFailure.NotFound, string.Empty, "Nie znaleziono aktywności.");

    private static ActivityResult ClosedFailure()
        => ActivityResult.Fail(ActivityFailure.Closed, string.Empty, "Aktywność jest zakończona lub anulowana i nie można jej zmieniać.");

    private static void Touch(CrmActivityTable activity, long employee)
    {
        activity.ModifiedDateTime = DateTime.UtcNow;
        activity.ModifiedBy = employee;
    }

    private async Task<ActivityResult> SaveAsync(long id, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return ActivityResult.Ok(id);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return ActivityResult.Fail(ActivityFailure.Conflict, string.Empty, ConflictMessage);
        }
    }

    private static void Apply(CrmActivityTable target, ActivityInput input)
    {
        target.CustId = input.CustId;
        target.OpportunityId = input.OpportunityId;
        target.ContactPersonRecId = input.ContactPersonRecId;
        target.ActivityTypeId = input.ActivityTypeId;
        target.Subject = input.Subject!.Trim();
        target.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        target.ActivityDate = input.ActivityDate!.Value.Date;
        target.OwnerId = input.OwnerId;
    }

    private async Task<Dictionary<string, string>> ValidateAsync(string company, ActivityInput input, CrmActivityTable? existing, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(input.Subject)) errors[nameof(ActivityInput.Subject)] = "Podaj temat aktywności.";
        else if (input.Subject.Trim().Length > 200) errors[nameof(ActivityInput.Subject)] = "Temat może mieć najwyżej 200 znaków.";
        if (input.ActivityDate == null) errors[nameof(ActivityInput.ActivityDate)] = "Podaj termin aktywności.";

        var customerOk = input.CustId > 0 && await _db.CustTables.InCompany(company)
            .AnyAsync(c => c.RecId == input.CustId && (c.IsActive || (existing != null && existing.CustId == c.RecId)), ct);
        if (!customerOk) errors[nameof(ActivityInput.CustId)] = "Wybierz klienta bieżącej spółki.";

        if (input.ContactPersonRecId != null)
        {
            var contactOk = customerOk && await _db.CrmContactPeople.InCompany(company).AnyAsync(c =>
                c.RecId == input.ContactPersonRecId && c.CustAccount == input.CustId
                && (c.IsActive || (existing != null && existing.ContactPersonRecId == c.RecId)), ct);
            if (!contactOk) errors[nameof(ActivityInput.ContactPersonRecId)] = "Wybierz kontakt wskazanego klienta.";
        }

        if (input.OpportunityId != null)
        {
            var opportunityOk = customerOk && await _db.CrmOpportunityTables.InCompany(company).AnyAsync(o =>
                o.RecId == input.OpportunityId && o.CustId == input.CustId
                && (o.Outcome == OpportunityOutcome.Open || (existing != null && existing.OpportunityId == o.RecId)), ct);
            if (!opportunityOk) errors[nameof(ActivityInput.OpportunityId)] = "Wybierz otwartą szansę wskazanego klienta.";
        }

        if (!await _db.CrmActivityTypeTables.AnyAsync(t => t.RecId == input.ActivityTypeId && t.IsActive, ct))
            errors[nameof(ActivityInput.ActivityTypeId)] = "Wybierz aktywny typ aktywności.";
        if (!(input.OwnerId > 0 && await _db.Employees.AnyAsync(e => e.RecId == input.OwnerId, ct)))
            errors[nameof(ActivityInput.OwnerId)] = "Wybierz osobę odpowiedzialną.";
        return errors;
    }
}
