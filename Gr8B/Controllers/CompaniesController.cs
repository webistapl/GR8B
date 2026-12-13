using Gr8B.Data;
using Gr8B.Models;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Gr8B.Controllers;

/// <summary>
/// Administracja spółkami i członkostwem (TSK-009). Rola Admin zarządza listą spółek i członkami,
/// ale nie otrzymuje przez to dostępu do danych spółek. Pełny model praw: US-035.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.UserAdministration)]
[Route("Admin/Companies")]
public class CompaniesController : Controller
{
    private static readonly Regex CodePattern = new("^[A-Z0-9]{2,10}$", RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<CompaniesController> _logger;

    public CompaniesController(AppDbContext db, UserManager<ApplicationUser> users, ILogger<CompaniesController> logger)
    {
        _db = db;
        _users = users;
        _logger = logger;
    }

    private const string ConflictMessage = "Spółka lub członkostwo zostały zmienione przez inną osobę. Odśwież stronę i ponów operację.";

    /// <summary>Zapis operacji administracyjnej: równoległa zmiana (xmin) to konflikt; równoległe nadanie tego samego członkostwa jest idempotentne.</summary>
    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            // Drugie równoczesne nadanie członkostwa temu samemu kontu: wiersz już istnieje, efekt jest ten sam.
            _db.ChangeTracker.Clear();
            return true;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var companies = await _db.Companies.AsNoTracking().OrderBy(c => c.DataAreaId).ToListAsync();
        var counts = await _db.CompanyMemberships.AsNoTracking().Where(m => m.RevokedDateTime == null)
            .GroupBy(m => m.CompanyRecId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(companies.Select(c => new CompanyListItemVM { Company = c, ActiveMembers = counts.GetValueOrDefault(c.RecId) }).ToList());
    }

    [HttpGet("Create")]
    public IActionResult Create() => View(new CompanyCreateVM());

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyCreateVM model)
    {
        var code = Companies.HttpCompanyContext.Normalize(model.DataAreaId);
        if (code == null || !CodePattern.IsMatch(code))
            ModelState.AddModelError(nameof(model.DataAreaId), "Kod: 2-10 znaków, wielkie litery lub cyfry.");
        else if (await _db.Companies.AnyAsync(c => c.DataAreaId == code))
            ModelState.AddModelError(nameof(model.DataAreaId), "Spółka o tym kodzie już istnieje.");
        if (!ModelState.IsValid)
            return View(model);

        _db.Companies.Add(new Company { DataAreaId = code!, CompanyName = model.CompanyName.Trim(), IsActive = true, CreatedDateTime = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        _logger.LogInformation("Utworzono spółkę {Code}", code);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:long}/SetActive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(long id, bool active, uint? version)
    {
        var company = await _db.Companies.FindAsync(id);
        if (company == null) return NotFound();
        // Wersja z listy jest wartością oryginalną: zmiana spółki w międzyczasie kończy się konfliktem, nie cichym nadpisaniem.
        if (version != null)
            _db.Entry(company).Property(c => c.Version).OriginalValue = version.Value;
        company.IsActive = active;
        if (!await TrySaveAsync())
            return Conflict(ConflictMessage);
        _logger.LogInformation("Spółka {Code}: aktywna={Active}", company.DataAreaId, active);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:long}/Members")]
    public async Task<IActionResult> Members(long id)
    {
        var company = await _db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.RecId == id);
        if (company == null) return NotFound();
        var members = (await _db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyRecId == id && m.RevokedDateTime == null).Select(m => m.UserId).ToListAsync()).ToHashSet();
        var users = await _users.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync();
        return View(new CompanyMembersVM
        {
            Company = company,
            Users = users.Select(u => new CompanyMemberRowVM
            {
                UserId = u.Id, UserName = u.UserName ?? u.Id, Email = u.Email, IsMember = members.Contains(u.Id)
            }).ToList()
        });
    }

    [HttpPost("{id:long}/Grant")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(long id, string userId)
    {
        var company = await _db.Companies.FindAsync(id);
        if (company == null) return NotFound();
        if (string.IsNullOrWhiteSpace(userId) || await _users.FindByIdAsync(userId) == null) return NotFound();

        var membership = await _db.CompanyMemberships.SingleOrDefaultAsync(m => m.CompanyRecId == id && m.UserId == userId);
        if (membership == null)
            _db.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = id, UserId = userId, CreatedDateTime = DateTime.UtcNow });
        else
            membership.RevokedDateTime = null;
        if (!await TrySaveAsync())
            return Conflict(ConflictMessage);
        _logger.LogInformation("Nadano członkostwo konta {UserId} w spółce {Code}", userId, company.DataAreaId);
        return RedirectToAction(nameof(Members), new { id });
    }

    [HttpPost("{id:long}/Revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(long id, string userId)
    {
        var membership = await _db.CompanyMemberships.SingleOrDefaultAsync(m => m.CompanyRecId == id && m.UserId == userId);
        if (membership == null) return NotFound();
        if (membership.RevokedDateTime == null)
        {
            membership.RevokedDateTime = DateTime.UtcNow;
            if (!await TrySaveAsync())
                return Conflict(ConflictMessage);
            _logger.LogInformation("Cofnięto członkostwo konta {UserId} w spółce {CompanyId}", userId, id);
        }
        return RedirectToAction(nameof(Members), new { id });
    }
}