using System.Diagnostics;
using System.Net;
using ClassMate.Models;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate.Controllers
{
    public class HomeController : Controller
    {
        private readonly DashboardService _dashboard;

        public HomeController(DashboardService dashboard)
        {
            _dashboard = dashboard;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            return await MvcApiSession.ReadAsync(HttpContext.Session, ct) is null
                ? View()
                : RedirectToAction(nameof(Dashboard));
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Dashboard(CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session is null)
            {
                return RedirectToAction(nameof(AccountController.Login), "Account");
            }

            try
            {
                var dashboard = await _dashboard.LoadAsync(session, ct);
                if (dashboard is null)
                {
                    Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                }
                return View(dashboard);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(AccountController.Login), "Account");
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
