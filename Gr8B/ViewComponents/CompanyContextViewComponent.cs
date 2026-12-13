using Gr8B.Companies;
using Microsoft.AspNetCore.Mvc;

namespace Gr8B.ViewComponents;

/// <summary>Widoczny kontekst spółki w topbarze (meta=false) i meta/skrypt dla AJAX w head (meta=true).</summary>
public sealed class CompanyContextViewComponent : ViewComponent
{
    private readonly ICompanyContext _company;
    private readonly ILogger<CompanyContextViewComponent> _logger;

    public CompanyContextViewComponent(ICompanyContext company, ILogger<CompanyContextViewComponent> logger)
    {
        _company = company;
        _logger = logger;
    }

    public async Task<IViewComponentResult> InvokeAsync(bool meta = false)
    {
        if (User.Identity?.IsAuthenticated != true)
            return Content(string.Empty);
        CompanyContextResult? result = null;
        try { result = await _company.ResolveAsync(allowRemembered: true); }
        catch (Exception ex)
        {
            // Wskaźnik jest informacyjny; egzekwowanie robi RequireCompany (fail closed).
            _logger.LogWarning(ex, "Nie można ustalić kontekstu spółki dla wskaźnika");
        }
        return View(meta ? "Meta" : "Default", result);
    }
}