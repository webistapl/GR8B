using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gr8B.Controllers
{
    /// <summary>Publiczna strona kodu odpowiedzi: bez menu i odczytów z bazy (layout publiczny).</summary>
    [Route("[controller]")]
    public class ErrorController : Controller
    {
        [AllowAnonymous]
        [HttpGet("{statusCode}")]
        public IActionResult Index(int statusCode)
        {
            var code = statusCode is >= 400 and <= 599 ? statusCode : StatusCodes.Status404NotFound;
            Response.StatusCode = code;
            return View(code);
        }
    }
}