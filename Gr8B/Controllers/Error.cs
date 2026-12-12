using Microsoft.AspNetCore.Mvc;

namespace Gr8B.Controllers
{
    [Route("[controller]")]
    public class ErrorController : Controller
    {
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [HttpGet("{statusCode}")]
        public IActionResult Index(int statusCode)
        {
            return View(statusCode);
        }
    }
}
