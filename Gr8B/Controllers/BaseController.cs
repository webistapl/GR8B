using Gr8B.Engine;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gr8B.Controllers
{
    public class BaseController : Controller
    {
        private readonly IMessageService _messageService;

        // Konstruktor wstrzykujący zależność
        public BaseController(IMessageService messageService)
        {
            _messageService = messageService;
        }

        // US-036: usunięto stały licznik ViewBag.UnreadMessages = 88 (żaden widok go nie odczytywał).
    }
}
