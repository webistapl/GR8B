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
                // Najpierw wykonaj asynchronicznie g��wne zapytanie do bazy
                var queryResult = await _context.SalesOrders
                    .Where(i => i.CreatedDate.HasValue)
                    .GroupBy(i => i.CreatedDate.Value.Month)
                    .Select(g => new
                    {
                        Month = g.Key,
                        Total = g.Sum(i => i.TotalAmount ?? 0)
                    })
                    .ToListAsync(); // Materializacja wynik�w z bazy

                // Teraz przetw�rz wyniki po stronie aplikacji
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
                _logger.LogError(ex, "B��d podczas pobierania danych o zarobkach");
                return StatusCode(500, "Wyst�pi� b��d podczas przetwarzania danych");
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
                _logger.LogError(ex, "B��d podczas �adowania menu");
                ViewBag.Menu = new List<MenuItem>(); // Zwr�� pust� list� w przypadku b��du
                return View();
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}