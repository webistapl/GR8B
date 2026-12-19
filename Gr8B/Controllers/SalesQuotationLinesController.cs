using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Engine.Pricing;
using Gr8B.Models;
using Gr8B.Services;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers
{
    /// <summary>
    /// Zapis pozycji oferty (TSK-019): jawne trasy na własnym kontrolerze, oferta z trasy (nie stała),
    /// towar i jednostka z kartoteki, spółka i autor po stronie serwera, jedna kalkulacja kwoty.
    /// </summary>
    [RequireCompany]
    [Route("SalesQuotationLines")]
    public class SalesQuotationLinesController : Controller
    {
        public const string EditableStatusCode = QuotationStatusCodes.Draft;

        private readonly AppDbContext _context;
        private readonly ICompanyContext _company;
        private readonly IUserContextService _userContext;

        public SalesQuotationLinesController(AppDbContext context, ICompanyContext company, IUserContextService userContext)
        {
            _context = context;
            _company = company;
            _userContext = userContext;
        }

        [HttpPost("{quotationId:long}/Add")]
        public async Task<IActionResult> Add(long quotationId, [FromBody] SalesQuotationLineInput input)
        {
            var (header, error) = await LoadEditableHeaderAsync(quotationId);
            if (error != null) return error;
            var (item, invalid) = await ValidateAsync(header!.DataAreaId, input);
            if (invalid != null) return invalid;

            var employee = await _userContext.RequireEmployeeRecIdAsync();
            var lineNum = (await _context.SalesQuotationLines
                .Where(l => l.QuotationId == quotationId)
                .Select(l => (int?)l.LineNum).MaxAsync() ?? 0) + 1;
            var line = new SalesQuotationLine
            {
                DataAreaId = header!.DataAreaId,
                QuotationId = quotationId,
                LineNum = lineNum,
                ItemId = item!.RecId,
                UnitId = item.UnitId,
                Description = DescriptionOf(input, item),
                SalesQty = input.Qty,
                SalesPrice = input.SalesPrice!.Value,
                LineDiscountPercent = input.DiscountPercentage,
                LineDiscountAmount = input.DiscountAmount,
                LineAmount = QuotationLineCalculator.Amount(input.Qty, input.SalesPrice.Value, input.DiscountPercentage, input.DiscountAmount),
                CreatedBy = employee,
                CreatedDateTime = DateTime.UtcNow
            };
            _context.SalesQuotationLines.Add(line);
            return await SaveLineAsync(line, header, employee);
        }

        [HttpPost("{quotationId:long}/Update/{lineId:long}")]
        public async Task<IActionResult> Update(long quotationId, long lineId, [FromBody] SalesQuotationLineInput input)
        {
            var (header, error) = await LoadEditableHeaderAsync(quotationId);
            if (error != null) return error;
            if (input?.Version == null)
                return BadRequest(new { message = "Brak tokenu wersji pozycji. Odśwież stronę." });
            // Pozycja musi należeć do oferty z trasy i do spółki kontekstu.
            var line = await _context.SalesQuotationLines.InCompany(header!.DataAreaId)
                .FirstOrDefaultAsync(l => l.RecId == lineId && l.QuotationId == quotationId);
            if (line == null) return NotFound();
            var (item, invalid) = await ValidateAsync(header.DataAreaId, input, line.ItemId);
            if (invalid != null) return invalid;
            var employee = await _userContext.RequireEmployeeRecIdAsync();
            _context.Entry(line).Property(l => l.Version).OriginalValue = input.Version.Value;

            line.ItemId = item!.RecId;
            line.UnitId = item.UnitId;
            line.Description = DescriptionOf(input, item);
            line.SalesQty = input.Qty;
            line.SalesPrice = input.SalesPrice!.Value;
            line.LineDiscountPercent = input.DiscountPercentage;
            line.LineDiscountAmount = input.DiscountAmount;
            line.LineAmount = QuotationLineCalculator.Amount(input.Qty, input.SalesPrice.Value, input.DiscountPercentage, input.DiscountAmount);
            line.ModifiedDateTime = DateTime.UtcNow;
            line.ModifiedBy = employee;
            return await SaveLineAsync(line, header, employee);
        }

        private async Task<IActionResult> SaveLineAsync(SalesQuotationLine line, SalesQuotationTable header, long employee)
        {
            // Aktualizacja nagłówka i pozycji w jednej transakcji SaveChanges sprawdza również xmin nagłówka.
            // Równoległe zamknięcie lub edycja oferty wycofuje cały zapis pozycji.
            header.ModifiedDateTime = DateTime.UtcNow;
            header.ModifiedBy = employee;
            _context.Entry(header).Property(q => q.ModifiedDateTime).IsModified = true;
            try
            {
                await _context.SaveChangesAsync();
                return Json(Result(line, header.CurrencyCodeNavigation?.CurrencyCode));
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return Conflict(new { message = "Oferta lub pozycja została zmieniona. Odśwież stronę." });
            }
        }

        private static object Result(SalesQuotationLine line, string? currencyCode) => new
        {
            id = line.RecId,
            version = line.Version,
            lineNumber = line.LineNum,
            amount = line.LineAmount,
            discountAmount = line.LineDiscountAmount ?? 0m,
            currency = currencyCode,
            total = MoneyFormat.Format(line.LineAmount, currencyCode) // waluta dokumentu, nie stała PLN
        };

        private static string DescriptionOf(SalesQuotationLineInput input, InventTable item)
            => string.IsNullOrWhiteSpace(input.Description)
                ? (item.ItemName ?? item.ItemId).Trim()[..Math.Min(100, (item.ItemName ?? item.ItemId).Trim().Length)]
                : input.Description.Trim();

        private async Task<(SalesQuotationTable? Header, IActionResult? Error)> LoadEditableHeaderAsync(long quotationId)
        {
            // Oferta innej spółki jest niewidoczna; pozycja nie może trafić do obcego dokumentu.
            var code = await _company.CodeAsync();
            var header = await _context.SalesQuotationTables.InCompany(code)
                .Include(q => q.SalesQuotationStatusNavigation)
                .Include(q => q.CurrencyCodeNavigation)
                .FirstOrDefaultAsync(q => q.RecId == quotationId);
            if (header == null) return (null, NotFound());
            if (header.SalesQuotationStatusNavigation?.StatusCode != EditableStatusCode)
                return (null, Conflict(new { message = "Oferta nie jest w statusie roboczym; pozycji nie można zmieniać." }));
            return (header, null);
        }

        private async Task<(InventTable? Item, IActionResult? Error)> ValidateAsync(string dataAreaId, SalesQuotationLineInput? input, long? existingItemId = null)
        {
            if (input == null) return (null, BadRequest(new { message = "Niepoprawne dane." }));
            if (input.Qty <= 0) return (null, BadRequest(new { message = "Ilość musi być większa niż 0." }));
            // Brak ceny to nie zero: puste pole nie może po cichu zamienić się w cenę 0.
            if (input.SalesPrice == null) return (null, BadRequest(new { message = "Podaj cenę pozycji." }));
            var price = input.SalesPrice.Value;
            if (price < 0) return (null, BadRequest(new { message = "Cena nie może być ujemna." }));
            if (price == 0m && !input.ConfirmZeroPrice)
                return (null, BadRequest(new { message = "Cena zero wymaga jawnego potwierdzenia.", requiresZeroPriceConfirmation = true }));
            if (input.DiscountPercentage < 0 || input.DiscountPercentage > 100)
                return (null, BadRequest(new { message = "Rabat musi mieścić się w przedziale 0-100%." }));
            // Rabat jest zapisywany jako numeric(5,2): nadmiarowa precyzja jest odrzucana, aby kwota nie była liczona z innej wartości niż zapisana.
            if (input.DiscountPercentage != decimal.Round(input.DiscountPercentage, 2))
                return (null, BadRequest(new { message = "Rabat może mieć najwyżej 2 miejsca po przecinku." }));
            const decimal maximum = 999999999999.999999m; // numeric(18,6) w modelu PostgreSQL
            if (input.Qty > maximum || price > maximum
                || input.Qty != decimal.Round(input.Qty, 6) || price != decimal.Round(price, 6))
                return (null, BadRequest(new { message = "Ilość i cena wymagają najwyżej 6 miejsc po przecinku i zakresu numeric(18,6)." }));
            if (input.DiscountAmount < 0 || input.DiscountAmount > maximum)
                return (null, BadRequest(new { message = "Rabat kwotowy nie może być ujemny." }));
            // Wspólna kalkulacja (US-011): rabat kwotowy nie może przekroczyć wartości po rabacie procentowym.
            if (!DocumentLineAmounts.TryNet(DocumentLineAmounts.Quotation(), input.Qty, price, input.DiscountPercentage, input.DiscountAmount, out var net, out var amountError))
                return (null, BadRequest(new { message = amountError }));
            if (net > maximum)
                return (null, BadRequest(new { message = "Kwota pozycji przekracza zakres numeric(18,6)." }));
            if (input.Description?.Trim().Length > 100)
                return (null, BadRequest(new { message = "Opis może mieć najwyżej 100 znaków." }));
            // Tylko kartoteka spółki oferty (decyzja 4.1); obca kartoteka jest odrzucana jak nieistniejąca.
            var item = await _context.InventTables.AsNoTracking().InCompany(dataAreaId)
                .FirstOrDefaultAsync(i => i.RecId == input.ItemId && (i.IsActive || i.RecId == existingItemId));
            if (item == null) return (null, BadRequest(new { message = "Wybierz towar z kartoteki." }));
            return (item, null);
        }
    }
}