using Gr8B.Models;
using Gr8B.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine
{
    /// <summary>Powiązanie konta Identity z pracownikiem. Do czasu jawnego powiązania (US-005/US-035, ADR-001) jest nim e-mail.</summary>
    public interface IEmployeeLinkStore
    {
        /// <summary>RecId aktywnych pracowników z e-mailem konta (bez rozróżniania wielkości liter). 0, 1 albo więcej.</summary>
        Task<IReadOnlyList<long>> FindActiveEmployeeIdsAsync(string accountId, CancellationToken ct = default);
    }

    /// <summary>
    /// Własny, krótkotrwały kontekst bazy: wyszukanie wywoływane z SaveChanges AppDbContext nie wchodzi w rekurencję
    /// i nie zależy od stanu śledzenia zmian bieżącego kontekstu.
    /// </summary>
    public sealed class EmployeeLinkStore : IEmployeeLinkStore
    {
        private readonly DbContextOptions<AppDbContext> _options;
        private readonly UserManager<ApplicationUser> _users;

        public EmployeeLinkStore(DbContextOptions<AppDbContext> options, UserManager<ApplicationUser> users)
        {
            _options = options;
            _users = users;
        }

        public async Task<IReadOnlyList<long>> FindActiveEmployeeIdsAsync(string accountId, CancellationToken ct = default)
        {
            var email = (await _users.FindByIdAsync(accountId))?.Email?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(email))
                return Array.Empty<long>();

            await using var db = new AppDbContext(_options);
            return await db.Employees.AsNoTracking()
                .Where(e => e.IsActive && e.Email != null && e.Email.ToLower() == email)
                .Select(e => e.RecId)
                .Take(2)
                .ToListAsync(ct);
        }
    }
}