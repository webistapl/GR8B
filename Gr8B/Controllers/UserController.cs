using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Linq;
using Gr8B.Models.Identity;
using Microsoft.AspNet.Identity;
using Gr8B.ViewModels;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers
{
    public class UserController : Controller
    {
        private readonly Microsoft.AspNetCore.Identity.RoleManager<IdentityRole> _roleManager;
        private readonly Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        private readonly ILogger<UsersController> _logger;
        /*
        public UsersController(
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<UsersController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }
        */
        public UserController(Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager,
                      Microsoft.AspNetCore.Identity.RoleManager<IdentityRole> roleManager,
                      SignInManager<ApplicationUser> signInManager,
                       ILogger<UsersController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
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
        public async Task<IActionResult> Create(CreateUserVM model, string[] selectedRoles)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRolesAsync(user, selectedRoles);
                TempData["Success"] = $"Użytkownik {user.Email} został utworzony.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> AssignRole(string userId, string role)
        {
            try
            {
                // Validate input parameters
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return BadRequest("User ID cannot be empty");
                }

                if (string.IsNullOrWhiteSpace(role))
                {
                    return BadRequest("Role cannot be empty");
                }

                // Find user
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return NotFound($"User with ID {userId} not found");
                }

                // Check if role exists
                var roleExists = await _roleManager.RoleExistsAsync(role);
                if (!roleExists)
                {
                    return NotFound($"Role {role} does not exist");
                }

                // Get current roles and remove them
                var currentRoles = await _userManager.GetRolesAsync(user);
                if (currentRoles.Any())
                {
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    if (!removeResult.Succeeded)
                    {
                        return StatusCode(StatusCodes.Status500InternalServerError,
                            $"Failed to remove existing roles: {string.Join(", ", removeResult.Errors.Select(e => e.Description))}");
                    }
                }

                // Add new role
                var addResult = await _userManager.AddToRoleAsync(user, role);
                if (!addResult.Succeeded)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError,
                        $"Failed to add role: {string.Join(", ", addResult.Errors.Select(e => e.Description))}");
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // Log the exception (you should have a logger injected)
                // _logger.LogError(ex, "Error assigning role {Role} to user {UserId}", role, userId);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected error occurred while assigning the role");
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            await _userManager.DeleteAsync(user);
            return RedirectToAction(nameof(Index));
        }


        public IActionResult ChangePassword()
        {
            return View();
        }
       

        [HttpPost]
        public async Task<IActionResult> ToggleLockout(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (user.LockoutEnd != null && user.LockoutEnd > DateTime.UtcNow)
            {
                // Odblokuj
                user.LockoutEnd = null;
            }
            else
            {
                // Zablokuj na 100 lat
                user.LockoutEnd = DateTime.UtcNow.AddYears(100);
            }

            await _userManager.UpdateAsync(user);
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string userId, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (result.Succeeded)
                return RedirectToAction(nameof(Index));

            TempData["ResetError"] = string.Join(", ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> AjaxCreate([FromBody] AjaxCreateUserVM model)
        {
            if (!ModelState.IsValid)
                return BadRequest("Nieprawidłowe dane");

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

            await _userManager.AddToRoleAsync(user, model.Role);
            return Ok();
        }

        [Authorize(Roles = "Administrator")]
        [Route("Admin/Users")]
        public class UsersController : Controller
        {
            private readonly Microsoft.AspNetCore.Identity.UserManager<IdentityUser> _userManager;
            private readonly Microsoft.AspNetCore.Identity.RoleManager<IdentityRole> _roleManager;
            private readonly ILogger<UsersController> _logger;


            [HttpGet("ManageRoles/{userId}")]
            public async Task<IActionResult> ManageRoles(string userId)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return NotFound();
                }

                var roles = await _roleManager.Roles.ToListAsync();
                var userRoles = await _userManager.GetRolesAsync(user);

                var model = new ManageRolesViewModel
                {
                    UserId = user.Id,
                    UserName = user.UserName,
                    Roles = roles.Select(role => new RoleSelectionViewModel
                    {
                        RoleId = role.Id,
                        RoleName = role.Name,
                        IsSelected = userRoles.Contains(role.Name)
                    }).ToList()
                };

                return View(model);
            }

            [HttpPost("ManageRoles/{userId}")]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> ManageRoles(string userId, ManageRolesViewModel model)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return NotFound();
                }

                var userRoles = await _userManager.GetRolesAsync(user);
                var result = await _userManager.RemoveFromRolesAsync(user, userRoles);

                if (!result.Succeeded)
                {
                    ModelState.AddModelError("", "Failed to remove existing roles");
                    return View(model);
                }

                var selectedRoles = model.Roles.Where(r => r.IsSelected).Select(r => r.RoleName);
                result = await _userManager.AddToRolesAsync(user, selectedRoles);

                if (!result.Succeeded)
                {
                    ModelState.AddModelError("", "Failed to add selected roles");
                    return View(model);
                }

                _logger.LogInformation("Roles for user {UserName} updated successfully", user.UserName);
                return RedirectToAction("Index", "Users");
            }
        }

    }
}
