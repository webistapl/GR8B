using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine
{
    public class UserContextService : IUserContextService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AppDbContext _context;

        public UserContextService(IHttpContextAccessor httpContextAccessor, AppDbContext context)
        {
            _httpContextAccessor = httpContextAccessor;
            _context = context;
        }

        public string? GetEmail()
        {
            return _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        }

        public async Task<long?> GetEmployeeRecIdAsync()
        {
            var email = GetEmail();
            if (string.IsNullOrEmpty(email))
                return null;

            var emp = await _context.Employees
                .Where(e => e.Email == email)
                .Select(e => e.RecId)
                .FirstOrDefaultAsync();

            return 11;// emp;
        }
    }

}
