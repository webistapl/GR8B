using Microsoft.AspNetCore.Mvc;

namespace Gr8B.Controllers
{
    public class SalesOrderLineController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
