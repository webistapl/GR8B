using System.Security.Claims;
using Gr8B.Models;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers;

/// <summary>
/// Ekran przydziałów praw operacji w spółce, macierz rola–prawo i historia zmian (US-035 / TSK-065).
/// Administruje rola Admin (UserAdministration), ale nie otrzymuje przez to żadnego prawa operacji ani dostępu do danych spółki.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.UserAdministration)]
public class OperationRightsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly IOperationRightService _rights;

    public OperationRightsController(AppDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, IOperationRightService rights)
    {
        _db = db;
        _users = users;
        _roles = roles;
        _rights = rights;
    }

    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private IActionResult Outcome(RightChangeResult result, IActionResult ok) => result switch
    {
        RightChangeResult.Changed or RightChangeResult.Unchanged => ok,
        RightChangeResult.NotFound => NotFound(),
        RightChangeResult.Conflict => Conflict("Przydział został zmieniony przez inną osobę. Odśwież stronę i ponów operację."),
        _ => BadRequest("Nieprawidłowe prawo, rola lub konto.")
    };

    [HttpGet("Admin/Companies/{id:long}/Rights")]
    public async Task<IActionResult> Index(long id)
    {
        var company = await _db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.RecId == id);
        if (company == null) return NotFound();
        var memberIds = await _db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyRecId == id && m.RevokedDateTime == null).Select(m => m.UserId).ToListAsync();
        var counts = (await _db.OperationRightAssignments.AsNoTracking()
            .Where(a => a.CompanyRecId == id && a.RevokedDateTime == null)
            .GroupBy(a => a.UserId).Select(g => new { g.Key, N = g.Count() }).ToListAsync()).ToDictionary(x => x.Key, x => x.N);
        var users = await _users.Users.AsNoTracking().Where(u => memberIds.Contains(u.Id)).OrderBy(u => u.UserName).ToListAsync();
        return View(new OperationRightsIndexVM
        {
            Company = company,
            Members = users.Select(u => new OperationRightMemberRowVM
            {
                UserId = u.Id, UserName = u.UserName ?? u.Id, ActiveRights = counts.GetValueOrDefault(u.Id)
            }).ToList()
        });
    }

    [HttpGet("Admin/Companies/{id:long}/Rights/Member/{userId}")]
    public async Task<IActionResult> Member(long id, string userId)
    {
        var company = await _db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.RecId == id);
        var user = await _users.FindByIdAsync(userId);
        if (company == null || user == null) return NotFound();
        var rows = (await _db.OperationRightAssignments.AsNoTracking()
            .Where(a => a.CompanyRecId == id && a.UserId == userId).ToListAsync()).ToDictionary(a => a.RightCode);
        var templates = await _db.RoleOperationRights.AsNoTracking().Select(r => r.RoleName).Distinct().OrderBy(r => r).ToListAsync();
        return View(new OperationRightMemberVM
        {
            Company = company, UserId = userId, UserName = user.UserName ?? user.Id, RoleTemplates = templates,
            Rights = OperationRights.All.Select(r => new OperationRightRowVM
            {
                Code = r.Code, Name = r.Name,
                Active = rows.TryGetValue(r.Code, out var a) && a.RevokedDateTime == null,
                Version = rows.TryGetValue(r.Code, out var v) ? v.Version : null
            }).ToList()
        });
    }

    [HttpPost("Admin/Companies/{id:long}/Rights/Grant")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(long id, string userId, string right, uint? version)
        => Outcome(await _rights.GrantAsync(id, userId, right, Actor, version),
            RedirectToAction(nameof(Member), new { id, userId }));

    [HttpPost("Admin/Companies/{id:long}/Rights/Revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(long id, string userId, string right, uint? version)
    {
        if (version == null) return BadRequest("Brak tokenu wersji (version). Odśwież stronę i ponów operację.");
        return Outcome(await _rights.RevokeAsync(id, userId, right, Actor, version.Value),
            RedirectToAction(nameof(Member), new { id, userId }));
    }

    [HttpPost("Admin/Companies/{id:long}/Rights/ApplyRole")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyRole(long id, string userId, string role)
    {
        if (string.IsNullOrWhiteSpace(role)) return BadRequest("Wskaż rolę.");
        var result = await _rights.ApplyRoleTemplateDetailedAsync(id, userId, role, Actor);
        TempData["RightsMessage"] = result.Describe();
        return RedirectToAction(nameof(Member), new { id, userId });
    }

    [HttpGet("Admin/Companies/{id:long}/Rights/History")]
    public async Task<IActionResult> History(long id)
    {
        var company = await _db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.RecId == id);
        if (company == null) return NotFound();
        var log = await _db.OperationRightChangeLogs.AsNoTracking()
            .Where(l => l.CompanyRecId == id).OrderByDescending(l => l.ChangedDateTime).ThenByDescending(l => l.RecId).Take(300).ToListAsync();
        var ids = log.SelectMany(l => new[] { l.UserId, l.ActorUserId }).Where(x => x != null).Distinct().ToList();
        var names = (await _users.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToListAsync())
            .ToDictionary(u => u.Id, u => u.UserName ?? u.Id);
        string Name(string? x) => x == null ? "" : names.GetValueOrDefault(x, x);
        return View(new OperationRightHistoryVM
        {
            Company = company,
            Rows = log.Select(l => new OperationRightHistoryRowVM
            {
                ChangedDateTime = l.ChangedDateTime, Kind = l.Kind, Action = l.Action, RightCode = l.RightCode,
                Subject = Name(l.UserId), Actor = Name(l.ActorUserId), Source = l.Source
            }).ToList()
        });
    }

    [HttpGet("Admin/OperationRights/Matrix")]
    public async Task<IActionResult> Matrix()
    {
        var roles = await _roles.Roles.AsNoTracking().Select(r => r.Name!).OrderBy(n => n).ToListAsync();
        var cells = await _db.RoleOperationRights.AsNoTracking().Select(r => new { r.RoleName, r.RightCode }).ToListAsync();
        return View(new OperationRightMatrixVM { Roles = roles, Cells = cells.Select(c => (c.RoleName, c.RightCode)).ToHashSet() });
    }

    [HttpPost("Admin/OperationRights/Matrix/Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MatrixAdd(string role, string right)
    {
        if (!await _roles.RoleExistsAsync(role ?? "")) return BadRequest("Nieznana rola.");
        return Outcome(await _rights.AddToMatrixAsync(role!, right, Actor), RedirectToAction(nameof(Matrix)));
    }

    [HttpPost("Admin/OperationRights/Matrix/Remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MatrixRemove(string role, string right)
        => Outcome(await _rights.RemoveFromMatrixAsync(role, right, Actor), RedirectToAction(nameof(Matrix)));
}
