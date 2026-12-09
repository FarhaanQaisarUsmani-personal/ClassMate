using System.Net;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class ChatsController : Controller
    {
        private readonly ChatApiService _api;

        public ChatsController(ChatApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var chats = await _api.GetChatsAsync(session, ct);
                return View(chats);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Login", "Account");
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Chats are temporarily unavailable.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var chat = await _api.GetChatAsync(session, id, ct);
                if (chat == null)
                {
                    return NotFound();
                }
                return View(chat);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Login", "Account");
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Chats are temporarily unavailable.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string body, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                TempData["ChatError"] = "Type a message first.";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var error = await _api.SendMessageAsync(session, id, body, ct);
                if (error != null)
                {
                    TempData["ChatError"] = error;
                }
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Login", "Account");
            }
            catch (HttpRequestException)
            {
                TempData["ChatError"] = "Your message could not be sent. Try again.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
