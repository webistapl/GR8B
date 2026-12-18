using Microsoft.AspNetCore.Mvc;

namespace Gr8B.Controllers
{
    public class MessageController : Controller
    {
        public object MessageService { get; private set; }

        public IActionResult Index()
        {
            return View();
        }


        public ActionResult UnreadedMessages()
        {
            //var userId = User.Identity.GetUserId();
            var count = 8; // DEMO (US-036): stała wartość, brak powiązania z MessageService; nie używać jako danych.
            // MessageService.GetUnreadMessagesCount(userId);

            return PartialView("_UnreadedMessages", count);
        }
    }
}
