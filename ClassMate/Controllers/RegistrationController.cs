using System.Text.Json;
using ClassMate.Models;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClassMate.Controllers
{
    public class RegistrationController : Controller
    {
        private readonly RegistrationApiService _api;

        public RegistrationController(RegistrationApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct) =>
            await MvcApiSession.ReadAsync(HttpContext.Session, ct) is null
                ? await ShowFormAsync(new RegistrationForm(), ct)
                : RedirectToAction(nameof(HomeController.Dashboard), "Home");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(RegistrationForm form, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return await ShowFormAsync(form, ct);
            }

            try
            {
                var problem = await _api.RegisterAsync(form, ct);
                if (problem is null)
                {
                    TempData["RegistrationSuccess"] = "Your student account was created.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var (key, messages) in problem.Errors)
                {
                    var field = key.ToLowerInvariant() switch
                    {
                        "displayname" => nameof(form.DisplayName),
                        "email" => nameof(form.Email),
                        "password" => nameof(form.Password),
                        "institutionid" => nameof(form.InstitutionId),
                        _ => ""
                    };
                    foreach (var message in messages)
                    {
                        ModelState.AddModelError(field, message);
                    }
                }
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                ModelState.AddModelError("", "Registration is temporarily unavailable. Please try again.");
            }

            return await ShowFormAsync(form, ct);
        }

        private async Task<IActionResult> ShowFormAsync(RegistrationForm form, CancellationToken ct)
        {
            try
            {
                var institutions = await _api.GetInstitutionsAsync(ct);
                form.Institutions = institutions.Select(item => new SelectListItem(item.Name, item.Id.ToString())).ToArray();
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                ModelState.AddModelError("", "The institution list is temporarily unavailable.");
            }
            return View(nameof(Index), form);
        }

        private static bool IsApiFailure(Exception exception, CancellationToken ct) =>
            exception is HttpRequestException or JsonException or FormatException
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);
    }
}
