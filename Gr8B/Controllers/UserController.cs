using System.Security.Claims;
using Gr8B.Models.Identity;
using Gr8B.Security;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Gr8B.Controllers
{
    [Authorize(Policy = AuthorizationPolicies.UserAdministration)]
    public class UserController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AdminAccessGuard _adminGuard;
        private readonly ILogger<UserController> _logger;

        public UserController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AdminAccessGuard adminGuard,
            ILogger<UserController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _adminGuard = adminGuard;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var users = _userManager.Users.ToList();
            var viewModel = new List<UserWithRolesVM>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                viewModel.Add(new UserWithRolesVM
                {
                    Id = user.Id,
                    Email = user.Email ?? "(brak e-mail)",
                    Roles = roles.ToList(),
                    LockoutEnd = user.LockoutEnd
                });
            }

            return View(viewModel);
        }

        public IActionResult Create()
        {
            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
            return View(new CreateUserVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateUserVM model, string[]? selectedRoles)
        {
            selectedRoles ??= Array.Empty<string>();

            if (!ModelState.IsValid)
            {
                ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
                return View(model);
            }

            foreach (var role in selectedRoles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                    ModelState.AddModelError("", $"Rola {role} nie istnieje.");
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                EmailConfirmed = true
            };

            if (ModelState.IsValid)
            {
                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    var rolesResult = await _userManager.AddToRolesAsync(user, selectedRoles);
                    if (rolesResult.Succeeded)
                    {
                        TempData["Success"] = $"Użytkownik {user.Email} został utworzony.";
                        return RedirectToAction(nameof(Index));
                    }

                    // Konto bez przypisanych ról nie zostaje: wycofaj utworzenie.
                    await _userManager.DeleteAsync(user);
                    foreach (var error in rolesResult.Errors)
                        ModelState.AddModelError("", error.Description);
                }
                else
                {
                    foreach (var error in result.Errors)
                        ModelState.AddModelError("", error.Description);
                }
            }

            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
            return View(model);
        }

        /// <summary>Dodaje rolę (idempotentnie), nie usuwając pozostałych ról użytkownika.</summary>
        [HttpPost]
        public async Task<IActionResult> AssignRole(string userId, string role)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return BadRequest("User ID cannot be empty");
            if (string.IsNullOrWhiteSpace(role))
                return BadRequest("Role cannot be empty");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound($"User with ID {userId} not found");

            if (!await _roleManager.RoleExistsAsync(role))
                return NotFound($"Role {role} does not exist");

            if (!await _userManager.IsInRoleAsync(user, role))
            {
                var addResult = await _userManager.AddToRoleAsync(user, role);
                if (!addResult.Succeeded)
                {
                    _logger.LogError("Nie udało się nadać roli {Role} użytkownikowi {UserId}: {Errors}",
                        role, userId, string.Join(", ", addResult.Errors.Select(e => e.Code)));
                    return StatusCode(StatusCodes.Status500InternalServerError,
                        $"Failed to add role: {string.Join(", ", addResult.Errors.Select(e => e.Description))}");
                }
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var result = await _adminGuard.DeleteUserAsync(userId, CurrentUserId());
            return ToActionResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleLockout(string userId)
        {
            var result = await _adminGuard.ToggleLockoutAsync(userId, CurrentUserId());
            return ToActionResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(string userId, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (!result.Succeeded)
                TempData["ResetError"] = string.Join(", ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> AjaxCreate([FromBody] AjaxCreateUserVM model)
        {
            if (!ModelState.IsValid)
                return BadRequest("Nieprawidłowe dane");

            if (!await _roleManager.RoleExistsAsync(model.Role))
                return BadRequest("Wybrana rola nie istnieje");

            var user = new ApplicationUser
            {
                Email = model.Email,
                UserName = model.Email,
                FirstName = model.FirstName,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors.First().Description);

            var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return BadRequest(roleResult.Errors.First().Description);
            }

            return Ok();
        }

        private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private IActionResult ToActionResult(AdminOperationResult result)
        {
            switch (result.Status)
            {
                case AdminOperationStatus.Succeeded:
                    return RedirectToAction(nameof(Index));
                case AdminOperationStatus.NotFound:
                    return NotFound();
                case AdminOperationStatus.SelfProtected:
                case AdminOperationStatus.LastAdminProtected:
                    TempData["ResetError"] = result.Error;
                    return RedirectToAction(nameof(Index));
                default:
                    _logger.LogError("Operacja administracyjna nie powiodła się: {Error}", result.Error);
                    TempData["ResetError"] = result.Error;
                    return RedirectToAction(nameof(Index));
            }
        }
    }
}
