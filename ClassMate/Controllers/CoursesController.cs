using System.Net;
using System.Text.Json;
using ClassMate.Models;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClassMate.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class CoursesController : Controller
    {
        private readonly CoursesApiService _api;

        public CoursesController(CoursesApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? semesterId, bool showChats, int? conversationId, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session is null)
            {
                return RedirectToAction(nameof(AccountController.Login), "Account");
            }

            try
            {
                var institution = await _api.GetInstitutionAsync(session, ct);
                var semesters = await _api.GetSemestersAsync(session, ct);
                var selection = semesterId ?? semesters.FirstOrDefault()?.Id;
                if (selection.HasValue && !semesters.Any(semester => semester.Id == selection))
                {
                    return NotFound("That semester is unavailable.");
                }

                var catalog = selection.HasValue ? await _api.GetAvailableAsync(session, selection.Value, ct) : [];
                var enrolled = selection.HasValue ? await _api.GetEnrolledAsync(session, selection.Value, ct) : [];
                var enrolledIds = enrolled.Select(course => course.Id).ToHashSet();
                var chats = showChats || conversationId.HasValue ? await _api.GetChatsAsync(session, ct) : null;
                CourseConversation? history = null;
                var historyUnavailable = false;
                if (conversationId.HasValue)
                {
                    try
                    {
                        history = await _api.GetChatAsync(session, conversationId.Value, ct);
                    }
                    catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
                    {
                        historyUnavailable = true;
                    }
                }

                return View(new CoursesPage
                {
                    Institution = institution,
                    SemesterId = selection,
                    Semesters = semesters.Select(semester => new SelectListItem(semester.Name, semester.Id.ToString())).ToArray(),
                    Available = catalog.Where(course => !enrolledIds.Contains(course.Id)).ToArray(),
                    Enrolled = enrolled,
                    Chats = chats,
                    History = history,
                    HistoryUnavailable = historyUnavailable
                });
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction(nameof(AccountController.Profile), "Account");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Student access is required.");
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Courses are temporarily unavailable.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Enroll(int semesterId, int courseId, CancellationToken ct) =>
            ChangeEnrollmentAsync(semesterId, courseId, withdraw: false, ct);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Withdraw(int semesterId, int courseId, CancellationToken ct) =>
            ChangeEnrollmentAsync(semesterId, courseId, withdraw: true, ct);

        private async Task<IActionResult> ChangeEnrollmentAsync(int semesterId, int courseId, bool withdraw, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session is null)
            {
                return RedirectToAction(nameof(AccountController.Login), "Account");
            }

            try
            {
                var error = await _api.ChangeEnrollmentAsync(session, courseId, withdraw, ct);
                TempData["EnrollmentStatus"] = error ?? (withdraw ? "Course withdrawn." : "Course enrollment saved.");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction(nameof(AccountController.Profile), "Account");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Student access is required.");
            }
            catch (Exception ex) when (IsApiFailure(ex, ct))
            {
                TempData["EnrollmentStatus"] = "Enrollment is temporarily unavailable.";
            }

            return RedirectToAction(nameof(Index), new { semesterId });
        }

        private static bool IsApiFailure(Exception exception, CancellationToken ct) =>
            exception is HttpRequestException or JsonException or FormatException
            || (exception is OperationCanceledException && !ct.IsCancellationRequested);
    }
}
