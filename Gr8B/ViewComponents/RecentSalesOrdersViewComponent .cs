using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;

namespace Gr8B.ViewComponents
{
    public class RecentSalesOrdersViewComponent : ViewComponent
    {
        private readonly AppDbContext _context;

        public RecentSalesOrdersViewComponent(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync(int count = 5)
        {
            var recentOrders = await _context.SalesOrders
                .Include(o => o.Cust)
                .Include(o => o.SalesRep)
                .OrderByDescending(o => o.ModifiedDateTime ?? o.CreatedDate)
                .Take(count)
                .ToListAsync();

            return View(recentOrders);
        }
    }
}
