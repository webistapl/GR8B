using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Linq.Expressions; // Dodaj tę dyrektywę using
using Microsoft.Extensions.Logging;

namespace Gr8B.Services
{
    public interface IMenuService
    {
        Task<List<MenuItem>> GetMenuForUserAsync(string[] userRoles);
    }

    public class MenuService : IMenuService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<MenuService> _logger;


        public MenuService(AppDbContext context)
        {
            _context = context;
        }

        public MenuService(AppDbContext context, ILogger<MenuService> logger)
        {
            _context = context;
            _logger = logger;
        }


        public async Task<List<MenuItem>> GetMenuForUserAsync(string[] userRoles)
        {
            try
            {
                var privilegedRoles = new[] { "Admin", "SuperAdmin" };
                bool isPrivileged = userRoles.Any(r => privilegedRoles.Contains(r, StringComparer.OrdinalIgnoreCase));

                




                // 1. Pobierz wszystkie aktywne pozycje z bazy (rodziców i dzieci)
                var allItems = await _context.MenuItems
                    .Where(m => m.IsActive)
                    .OrderBy(m => m.OrderPosition)
                    .AsNoTracking()
                    .ToListAsync();

                // 2. Filtruj po roli - lokalnie, NIE w SQL (unikamy OPENJSON)
                /*
                var filtered = allItems
                    .Where(m => string.IsNullOrEmpty(m.RequiredRole) || userRoles.Any(r => string.Equals(r, m.RequiredRole, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                */

                var filtered = allItems
                    .Where(m => isPrivileged || string.IsNullOrEmpty(m.RequiredRole) || userRoles.Contains(m.RequiredRole))
                    .ToList();


                // 3. Grupuj dzieci do rodziców (ParentId → InverseParent)
                var itemsById = filtered.ToDictionary(m => m.Id);
                foreach (var child in filtered.Where(c => c.ParentId != null))
                {
                    if (itemsById.TryGetValue(child.ParentId.Value, out var parent))
                    {
                        parent.InverseParent ??= new List<MenuItem>();
                        parent.InverseParent.Add(child);
                    }
                }

                // 4. Zwróć tylko korzenie menu (ParentId == null)
                return filtered.Where(m => m.ParentId == null).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd podczas ładowania menu");
                return new List<MenuItem>();
            }
        }


    }
}