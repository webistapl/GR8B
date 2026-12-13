using Gr8B.Companies;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace Gr8B.Controllers;

/// <summary>OP-01: wybór aktywnej spółki spośród spółek, w których konto ma aktywne członkostwo.</summary>
[Route("Company")]
public class CompanyController : Controller
{
    private readonly ICompanyContext _company;
    private readonly ILogger<CompanyController> _logger;

    public CompanyController(ICompanyContext company, ILogger<CompanyController> logger)
    {
        _company = company;
        _logger = logger;
    }

    [HttpGet("Select")]
    public async Task<IActionResult> Select(string? returnUrl)
        => View(await BuildAsync(returnUrl, null));

    [HttpPost("Select")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Select(string? company, string? returnUrl)
    {
        var code = HttpCompanyContext.Normalize(company);
        var memberships = await _company.GetMembershipsAsync(HttpContext.RequestAborted);
        var chosen = memberships.FirstOrDefault(c => c.DataAreaId == code);
        if (chosen == null)
        {
            _logger.LogWarning("Odrzucono wybór spółki {Code}: brak aktywnego członkostwa", code);
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View(await BuildAsync(returnUrl, "Nie masz dostępu do wskazanej spółki."));
        }

        _company.Remember(chosen.DataAreaId);
        var target = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Select", "Company")!;
        return Redirect(WithCompany(target, chosen.DataAreaId));
    }

    /// <summary>
    /// Ustawia dokładnie jedną spółkę w lokalnym URL: usuwa każdy wcześniejszy parametr company (bez względu na wielkość
    /// liter), zachowuje pozostałe parametry, ich kolejność i fragment, i dopisuje wybraną spółkę.
    /// </summary>
    internal static string WithCompany(string localUrl, string dataAreaId)
    {
        var hash = localUrl.IndexOf('#');
        var fragment = hash >= 0 ? localUrl[hash..] : string.Empty;
        var withoutFragment = hash >= 0 ? localUrl[..hash] : localUrl;
        var q = withoutFragment.IndexOf('?');
        var path = q >= 0 ? withoutFragment[..q] : withoutFragment;
        var query = q >= 0 ? withoutFragment[(q + 1)..] : string.Empty;

        var kept = query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(pair =>
            {
                var name = pair.Split('=', 2)[0];
                return !string.Equals(Uri.UnescapeDataString(name.Replace('+', ' ')), CompanyContextNames.Query, StringComparison.OrdinalIgnoreCase);
            })
            .Append($"{CompanyContextNames.Query}={Uri.EscapeDataString(dataAreaId)}");
        return path + "?" + string.Join("&", kept) + fragment;
    }

    private async Task<CompanySelectVM> BuildAsync(string? returnUrl, string? error)
    {
        var current = await _company.ResolveAsync(allowRemembered: true, HttpContext.RequestAborted);
        return new CompanySelectVM
        {
            Companies = await _company.GetMembershipsAsync(HttpContext.RequestAborted),
            CurrentCode = current.Resolved ? current.Company!.DataAreaId : null,
            ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null,
            Error = error
        };
    }
}