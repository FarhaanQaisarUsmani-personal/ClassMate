using System.Net;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminChatsController : Controller
    {
        private readonly ChatApiService _api;

        public AdminChatsController(ChatApiService api)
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
                var chats = await _api.GetAllChatsAsync(session, ct);
                return View(chats);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Login", "Account");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Administrator access is required.");
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Chats are temporarily unavailable.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(int id, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                await _api.ArchiveChatAsync(session, id, ct);
                TempData["AdminChatsStatus"] = "The chat is archived.";
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Login", "Account");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Administrator access is required.");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                TempData["AdminChatsStatus"] = "That chat does not exist.";
            }
            catch (HttpRequestException)
            {
                TempData["AdminChatsStatus"] = "The chat could not be archived. Try again.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
