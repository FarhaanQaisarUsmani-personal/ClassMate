using System.Net;
using System.Text.Json;
using ClassMate.Models;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ClassMate.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AccountController : Controller
    {
        private readonly AccountApiService _api;
        private readonly SessionOptions _sessionOptions;

        public AccountController(AccountApiService api, IOptions<SessionOptions> sessionOptions)
        {
            _api = api;
            _sessionOptions = sessionOptions.Value;
        }

        [HttpGet]
        public async Task<IActionResult> Login(CancellationToken ct) =>
            await MvcApiSession.ReadAsync(HttpContext.Session, ct) is null
                ? View(new LoginForm())
                : RedirectToAction(nameof(HomeController.Dashboard), "Home");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }
            if (await MvcApiSession.ReadAsync(HttpContext.Session, ct) is not null)
            {
                return RedirectToAction(nameof(HomeController.Dashboard), "Home");
            }

            try
            {
                var sessionCookie = await _api.LoginAsync(form, ct);
                if (sessionCookie is not null)
                {
                    MvcApiSession.Store(HttpContext.Session, sessionCookie);
                    return RedirectToAction(nameof(HomeController.Dashboard), "Home");
                }
                ModelState.AddModelError("", "The email or password is incorrect.");
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                ModelState.AddModelError("", "Sign-in is temporarily unavailable. Please try again.");
            }
            return View(form);
        }

        [HttpGet]
        public async Task<IActionResult> Profile(CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            return session is null ? RedirectToAction(nameof(Login)) : await ShowProfileAsync(session, null, ct);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile([Bind(Prefix = "Form")] ProfileForm form, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session is null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _api.UpdateProfileAsync(session, form, ct);
                    TempData["ProfileSaved"] = "Your profile was updated.";
                    return RedirectToAction(nameof(Profile));
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await ClearSessionAsync();
                    return RedirectToAction(nameof(Login));
                }
                catch (Exception ex) when (IsApiFailure(ex, ct))
                {
                    ModelState.AddModelError("", "Your profile could not be saved. Please try again.");
                }
            }
            return await ShowProfileAsync(session, form, ct);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout(CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            var confirmed = true;
            try
            {
                if (session is not null)
                {
                    await _api.LogoutAsync(session, ct);
                }
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                // An expired or already revoked API session is signed out.
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                confirmed = false;
            }
            finally
            {
                await ClearSessionAsync();
            }

            TempData["LogoutStatus"] = confirmed ? "You are signed out."
                : "You are signed out of this browser. The API could not confirm sign-out.";
            return RedirectToAction(nameof(Login));
        }

        private async Task<IActionResult> ShowProfileAsync(string session, ProfileForm? form, CancellationToken ct)
        {
            try
            {
                var profile = await _api.GetProfileAsync(session, ct);
                var canManageUsers = false;
                try
                {
                    canManageUsers = await _api.CanManageUsersAsync(session, ct);
                }
                catch (Exception ex) when (IsApiFailure(ex, ct))
                {
                    // An unavailable admin check must not prevent use of the profile.
                }
                return View(nameof(Profile), new ProfilePage(profile, form ?? new ProfileForm
                {
                    DisplayName = profile.DisplayName ?? ""
                }, canManageUsers));
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                await ClearSessionAsync();
                return RedirectToAction(nameof(Login));
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Your profile is temporarily unavailable.");
            }
        }

        private async Task ClearSessionAsync()
        {
            HttpContext.Session.Clear();
            await HttpContext.Session.CommitAsync();
            Response.Cookies.Delete(_sessionOptions.Cookie.Name!, _sessionOptions.Cookie.Build(HttpContext));
        }

        private static bool IsApiFailure(Exception exception, CancellationToken ct) =>
            exception is HttpRequestException or JsonException or FormatException
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);
    }
}
