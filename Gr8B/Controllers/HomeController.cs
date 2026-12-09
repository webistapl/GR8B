using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using Gr8B.DTO;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Services;
using Microsoft.AspNetCore.Mvc;

namespace Gr8B.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMenuService _menuService;
        private readonly IMessageService _messageService;
        private readonly AppDbContext _context;

        public HomeController(
            IMenuService menuService,
            IMessageService messageService,
            ILogger<HomeController> logger,
            AppDbContext context) : base(messageService)
        {
            _menuService = menuService;
            _messageService = messageService;
            _logger = logger;
            _context = context;
        }
        /*
        public async Task<IActionResult> GetEarningsData()
        {
            try
            {
                // Najpierw wykonaj asynchronicznie g³ówne zapytanie do bazy
                var queryResult = await _context.SalesOrders
                    .Where(i => i.CreatedDate.HasValue)
                    .GroupBy(i => i.CreatedDate.Value.Month)
                    .Select(g => new
                    {
                        Month = g.Key,
                        Total = g.Sum(i => i.TotalAmount ?? 0)
                    })
                    .ToListAsync(); // Materializacja wyników z bazy

                // Teraz przetwórz wyniki po stronie aplikacji
                var result = queryResult
                    .Select(x => new ChartPointDto
                    {
                        Label = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(x.Month),
                        Value = x.Total
                    })
                    .OrderBy(p => DateTime.ParseExact(p.Label, "MMMM", CultureInfo.CurrentCulture).Month)
                    .ToList();

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "B³¹d podczas pobierania danych o zarobkach");
                return StatusCode(500, "Wyst¹pi³ b³¹d podczas przetwarzania danych");
            }
        }
        */

        public async Task<IActionResult> GetEarningsData()
        {
            try
            {
                var orders =  _context.SalesOrders
                    .Where(i => i.CreatedDate.HasValue && i.TotalAmount.HasValue)
                    .ToList();

                var monthsWithTotals = orders
                    .GroupBy(i => i.CreatedDate.Value.Month)
                    .Select(g => new ChartPointDto
                    {
                        Label = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key),
                        Value = g.Sum(i => i.TotalAmount.Value)
                    })
                    .OrderBy(x => DateTime.ParseExact(x.Label, "MMMM", CultureInfo.CurrentCulture).Month)
                    .ToList();

                return Json(monthsWithTotals);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting earnings data");
                return StatusCode(500, "Error processing data");
            }
        }




        public async Task<IActionResult> Index()
        {
            try
            {
                var userRoles = User.Claims
                    .Where(c => c.Type == ClaimTypes.Role)
                    .Select(c => c.Value)
                    .ToArray();

                var menu = await _menuService.GetMenuForUserAsync(userRoles);
                ViewBag.Menu = menu;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "B³¹d podczas ³adowania menu");
                ViewBag.Menu = new List<MenuItem>(); // Zwróæ pust¹ listê w przypadku b³êdu
                return View();
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}