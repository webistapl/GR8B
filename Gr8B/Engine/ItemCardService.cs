using Gr8B.Companies;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ItemResult(long RecId, IReadOnlyDictionary<string, string> Errors, bool NotFound = false)
{
    public bool Succeeded => !NotFound && Errors.Count == 0;
    public static ItemResult Ok(long id) => new(id, new Dictionary<string, string>());
    public static ItemResult Fail(string field, string message) => new(0, new Dictionary<string, string> { [field] = message });
    public static ItemResult Missing() => new(0, new Dictionary<string, string>(), true);
}

/// <summary>
/// Kartoteka towarów i usług (TSK-015, US-008): zapis bez domyślnych RecId słowników, rodzaj (towar/usługa) odrębny od
/// sposobu realizacji, kontrola wersji oraz brak niekontrolowanego usuwania kartoteki użytej w dokumentach.
/// Kartoteka należy do spółki (company-isolation-map.md, decyzja 4.1): kod jest unikalny w spółce, a odczyt i zapis
/// dotyczą wyłącznie kartotek zweryfikowanej spółki żądania.
/// </summary>
public sealed class ItemCardService
{
    public const string ConflictMessage = "Kartoteka została zmieniona przez inną osobę. Odśwież stronę i ponów zmianę.";
    public const string UsedMessage = "Kartoteka jest użyta w dokumentach. Historia pozostaje: wycofaj ją (dezaktywuj) zamiast usuwać.";
    public const string DuplicateCodeMessage = "Kartoteka o tym kodzie już istnieje w tej spółce.";
    public const string KindOfUsedMessage = "Kartoteka jest użyta w dokumentach, więc nie można zmienić jej rodzaju.";

    /// <summary>
    /// Ograniczenie bazy (trigger migracji ItemKindOfUsedItemGuard): zmiana rodzaju czeka na transakcje zapisujące pozycje
    /// dokumentów z tą kartoteką i odmawia, jeśli po ich zakończeniu kartoteka jest użyta.
    /// </summary>
    public const string KindOfUsedConstraint = "CK_InventTable_KindOfUsedItem";

    private readonly AppDbContext _db;
    private readonly IUserContextService _user;
    private readonly ICompanyContext _company;

    public ItemCardService(AppDbContext db, IUserContextService user, ICompanyContext company)
    {
        _db = db;
        _user = user;
        _company = company;
    }

    /// <summary>Kartoteki zweryfikowanej spółki żądania; kartoteka innej spółki jest traktowana jak nieistniejąca.</summary>
    public async Task<IQueryable<InventTable>> OwnAsync(CancellationToken ct = default)
        => _db.InventTables.InCompany(await _company.CodeAsync(ct));

    /// <summary>Słowniki wymagane przez kartotekę, w których brak aktywnej pozycji: formularz pokazuje je zamiast zgadywać RecId.</summary>
    public async Task<IReadOnlyList<string>> MissingDictionariesAsync(CancellationToken ct = default)
    {
        var missing = new List<string>();
        if (!await _db.UnitTables.AnyAsync(u => u.IsActive, ct)) missing.Add("jednostek miary");
        if (!await _db.CurrencyTables.AnyAsync(c => c.IsActive, ct)) missing.Add("walut");
        if (!await _db.InventGroupTables.AnyAsync(g => g.IsActive, ct)) missing.Add("grup towarowych");
        if (!await _db.InventTypeTables.AnyAsync(t => t.IsActive, ct)) missing.Add("typów produktu");
        return missing;
    }

    /// <summary>Czy kartoteka występuje w dokumentach sprzedaży lub zakupu (wtedy wolno ją tylko wycofać).</summary>
    public async Task<bool> IsUsedAsync(long id, CancellationToken ct = default)
        => await _db.SalesQuotationLines.AnyAsync(l => l.ItemId == id, ct)
           || await _db.SalesOrderLines.AnyAsync(l => l.ItemId == id, ct)
           || await _db.SalesAgreementLines.AnyAsync(l => l.ItemId == id, ct)
           || await _db.SalesInvoiceLines.AnyAsync(l => l.ItemId == id, ct)
           || await _db.PurchOrderLines.AnyAsync(l => l.ItemId == id, ct);

    public async Task<ItemResult> CreateAsync(InventTableVM input, CancellationToken ct = default)
    {
        var dataAreaId = await _company.CodeAsync(ct);
        var errors = await ValidateAsync(input, null, dataAreaId, ct);
        if (errors.Count > 0) return new(0, errors);
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        var entity = new InventTable { DataAreaId = dataAreaId, CreatedBy = employee, CreatedDateTime = DateTime.UtcNow };
        Apply(entity, input);
        _db.InventTables.Add(entity);
        return await SaveAsync(entity, ct);
    }

    public async Task<ItemResult> UpdateAsync(InventTableVM input, CancellationToken ct = default)
    {
        var entity = await (await OwnAsync(ct)).FirstOrDefaultAsync(i => i.RecId == input.RecId, ct);
        if (entity == null) return ItemResult.Missing();
        if (entity.Version != input.Version) return ItemResult.Fail(string.Empty, ConflictMessage);
        var errors = await ValidateAsync(input, entity, entity.DataAreaId, ct);
        if (errors.Count > 0) return new(0, errors);
        var employee = await _user.RequireEmployeeRecIdAsync(ct);
        _db.Entry(entity).Property(i => i.Version).OriginalValue = input.Version;
        Apply(entity, input);
        entity.ModifiedBy = employee;
        entity.ModifiedDateTime = DateTime.UtcNow;
        return await SaveAsync(entity, ct);
    }

    /// <summary>Usuwa tylko nieużytą kartotekę; użytą trzeba wycofać, aby dokumenty zachowały historię.</summary>
    public async Task<ItemResult> DeleteAsync(long id, uint version, CancellationToken ct = default)
    {
        var entity = await (await OwnAsync(ct)).FirstOrDefaultAsync(i => i.RecId == id, ct);
        if (entity == null) return ItemResult.Missing();
        if (entity.Version != version) return ItemResult.Fail(string.Empty, ConflictMessage);
        if (await IsUsedAsync(id, ct)) return ItemResult.Fail(string.Empty, UsedMessage);
        _db.Entry(entity).Property(i => i.Version).OriginalValue = version;
        _db.InventTables.Remove(entity);
        return await SaveAsync(entity, ct);
    }

    private static void Apply(InventTable target, InventTableVM input)
    {
        target.ItemId = input.ItemId!.Trim();
        target.ItemName = input.ItemName!.Trim();
        target.Ean = string.IsNullOrWhiteSpace(input.Ean) ? null : input.Ean.Trim();
        target.ItemKind = input.ItemKind!;
        target.FulfillmentMethod = input.FulfillmentMethod!;
        target.Length = input.Length;
        target.Width = input.Width;
        target.Height = input.Height;
        target.Weight = input.Weight;
        target.PackQty = input.PackQty;
        target.PalletQty = input.PalletQty;
        target.Price = input.Price;
        target.CurrencyId = input.CurrencyId!.Value;
        target.VendorId = input.VendorId;
        target.InventGroupId = input.InventGroupId!.Value;
        target.InventTypeId = input.InventTypeId!.Value;
        target.UnitId = input.UnitId!.Value;
        target.IsActive = input.IsActive;
    }

    private async Task<Dictionary<string, string>> ValidateAsync(InventTableVM input, InventTable? existing, string dataAreaId, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();
        var itemId = input.ItemId?.Trim();
        if (string.IsNullOrEmpty(itemId)) errors[nameof(input.ItemId)] = "Podaj kod kartoteki.";
        else if (itemId.Length > 50) errors[nameof(input.ItemId)] = "Kod może mieć najwyżej 50 znaków.";
        else if (await _db.InventTables.InCompany(dataAreaId).AnyAsync(i => i.ItemId == itemId && i.RecId != input.RecId, ct))
            errors[nameof(input.ItemId)] = DuplicateCodeMessage;
        var name = input.ItemName?.Trim();
        if (string.IsNullOrEmpty(name)) errors[nameof(input.ItemName)] = "Podaj nazwę kartoteki.";
        else if (name.Length > 255) errors[nameof(input.ItemName)] = "Nazwa może mieć najwyżej 255 znaków.";
        if (input.Ean?.Trim().Length > 50) errors[nameof(input.Ean)] = "EAN może mieć najwyżej 50 znaków.";

        if (!ItemKinds.All.Contains(input.ItemKind)) errors[nameof(input.ItemKind)] = "Wybierz rodzaj: towar albo usługa.";
        else if (existing != null && existing.ItemKind != input.ItemKind && await IsUsedAsync(existing.RecId, ct))
            // Realizacja użytej pozycji (dostawa towaru albo akceptacja wykonania usługi) zależy od rodzaju.
            errors[nameof(input.ItemKind)] = KindOfUsedMessage;
        if (!FulfillmentMethods.All.Contains(input.FulfillmentMethod))
            errors[nameof(input.FulfillmentMethod)] = "Wybierz sposób realizacji: zakup, produkcja albo praca własna.";

        // Słownik: aktywna pozycja albo wartość zachowana z kartoteki (mogła zostać wycofana po zapisie).
        var (keepUnit, keepCurrency, keepGroup, keepType) = (existing?.UnitId, existing?.CurrencyId, existing?.InventGroupId, existing?.InventTypeId);
        if (input.UnitId is not { } unit || !await _db.UnitTables.AnyAsync(u => u.RecId == unit && (u.IsActive || u.RecId == keepUnit), ct))
            errors[nameof(input.UnitId)] = "Wybierz aktywną jednostkę miary.";
        if (input.CurrencyId is not { } currency || !await _db.CurrencyTables.AnyAsync(c => c.RecId == currency && (c.IsActive || c.RecId == keepCurrency), ct))
            errors[nameof(input.CurrencyId)] = "Wybierz aktywną walutę ceny.";
        if (input.InventGroupId is not { } group || !await _db.InventGroupTables.AnyAsync(g => g.RecId == group && (g.IsActive || g.RecId == keepGroup), ct))
            errors[nameof(input.InventGroupId)] = "Wybierz aktywną grupę towarową.";
        if (input.InventTypeId is not { } type || !await _db.InventTypeTables.AnyAsync(t => t.RecId == type && (t.IsActive || t.RecId == keepType), ct))
            errors[nameof(input.InventTypeId)] = "Wybierz aktywny typ produktu.";
        if (input.VendorId is { } vendor && !await _db.VendTables.AnyAsync(v => v.RecId == vendor, ct))
            errors[nameof(input.VendorId)] = "Wybrany dostawca nie istnieje.";

        if (input.Price is < 0) errors[nameof(input.Price)] = "Cena nie może być ujemna.";
        if (input.PackQty is <= 0) errors[nameof(input.PackQty)] = "Ilość w opakowaniu musi być dodatnia.";
        if (input.PalletQty is <= 0) errors[nameof(input.PalletQty)] = "Ilość na palecie musi być dodatnia.";
        return errors;
    }

    private async Task<ItemResult> SaveAsync(InventTable entity, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return ItemResult.Ok(entity.RecId);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return ItemResult.Fail(string.Empty, ConflictMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { ConstraintName: KindOfUsedConstraint })
        {
            // Dokument z tą kartoteką powstał równolegle po wstępnym sprawdzeniu: baza odmawia zmiany rodzaju.
            _db.ChangeTracker.Clear();
            return ItemResult.Fail(nameof(InventTableVM.ItemKind), KindOfUsedMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            _db.ChangeTracker.Clear();
            // Równoległy zapis tego samego kodu w tej spółce: rozstrzyga indeks UQ_InventTable_Company_ItemId.
            return ItemResult.Fail(nameof(InventTableVM.ItemId), DuplicateCodeMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } && _db.Entry(entity).State == EntityState.Deleted)
        {
            // Równoległy dokument mógł użyć kartoteki po sprawdzeniu: baza odrzuca usunięcie.
            _db.ChangeTracker.Clear();
            return ItemResult.Fail(string.Empty, UsedMessage);
        }
    }
}
