using System.Net;
using System.Text.Json;
using ClassMate.Models;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ClassMate.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminUsersController : Controller
    {
        private readonly AccountApiService _api;
        private IReadOnlyList<AdminUserRow> _users = [];
        private string _sessionCookie = "";

        public AdminUsersController(AccountApiService api)
        {
            _api = api;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var ct = HttpContext.RequestAborted;
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session is null)
            {
                context.Result = RedirectToAction(nameof(AccountController.Login), "Account");
                return;
            }

            try
            {
                // The API's Admin policy is the authority on every MVC admin action.
                _users = await _api.ListUsersAsync(session, ct);
                _sessionCookie = session;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                context.Result = RedirectToAction(nameof(AccountController.Profile), "Account");
                return;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                context.Result = StatusCode(StatusCodes.Status403Forbidden, "Administrator access is required.");
                return;
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                context.Result = StatusCode(StatusCodes.Status503ServiceUnavailable, "The user list is temporarily unavailable.");
                return;
            }

            await next();
        }

        [HttpGet]
        public IActionResult Index() => View(_users);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Disable(string id, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            try
            {
                await _api.DisableUserAsync(_sessionCookie, id, ct);
                TempData["AdminUsersStatus"] = "The student account is disabled.";
                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction(nameof(AccountController.Profile), "Account");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    "Only Student accounts without the Admin role can be disabled. You cannot disable your own account.");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound("The account does not exist.");
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                TempData["AdminUsersStatus"] = "The account could not be disabled. Try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        private static bool IsApiFailure(Exception exception, CancellationToken ct) =>
            exception is HttpRequestException or JsonException or FormatException
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);
    }
}
