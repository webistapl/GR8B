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

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var userId = 7;// User.Identity.Name; // lub GetUserId() jeśli masz Identity
            int unreadCount = 88;// _messageService.GetUnreadMessagesCount(userId);

            ViewBag.UnreadMessages = unreadCount;

            base.OnActionExecuting(filterContext);
        }
    }
}
