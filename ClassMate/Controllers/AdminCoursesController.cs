using System.Net;
using System.Text.Json;
using ClassMate.Models;
using ClassMate.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminCoursesController : Controller
    {
        private readonly CoursesApiService _api;

        public AdminCoursesController(CoursesApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public Task<IActionResult> Index(int? institutionId, int? semesterId, int? editId, CancellationToken ct) =>
            WithAdminAsync(async (session, courses) =>
            {
                var edit = courses.FirstOrDefault(course => course.Id == editId);
                if (editId.HasValue && edit is null)
                {
                    return NotFound();
                }
                var form = edit is null ? null : new AdminCourseForm
                {
                    InstitutionId = edit.InstitutionId, SemesterId = edit.SemesterId,
                    Code = edit.Code, Title = edit.Title
                };
                return await ShowAsync(session, courses, institutionId, semesterId, editId, form, ct);
            }, ct);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Save(int? institutionId, int? semesterId, int? editId,
            [Bind(Prefix = "Form")] AdminCourseForm form, CancellationToken ct) =>
            WithAdminAsync(async (session, courses) =>
            {
                var semesters = await _api.GetAdminSemestersAsync(session, ct);
                if (form.InstitutionId > 0 && form.SemesterId > 0 &&
                    !semesters.Any(term => term.Id == form.SemesterId && term.InstitutionId == form.InstitutionId))
                {
                    ModelState.AddModelError("Form.SemesterId", "Select a semester that belongs to the institution.");
                }
                if (ModelState.IsValid)
                {
                    var error = await _api.ChangeCourseAsync(session, editId, form, ct);
                    if (error is null)
                    {
                        TempData["CourseStatus"] = editId.HasValue ? "Course updated." : "Course added.";
                        return RedirectToAction(nameof(Index), new { institutionId, semesterId });
                    }
                    var field = error.Contains("course code already exists", StringComparison.OrdinalIgnoreCase)
                        ? "Form.Code"
                        : error.Contains("Semester must belong", StringComparison.OrdinalIgnoreCase) ? "Form.SemesterId" : "";
                    ModelState.AddModelError(field, error);
                }
                return await ShowAsync(session, courses, institutionId, semesterId, editId, form, ct, semesters);
            }, ct);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Remove(int id, int? institutionId, int? semesterId, CancellationToken ct) =>
            WithAdminAsync(async (session, _) =>
            {
                var error = await _api.ChangeCourseAsync(session, id, null, ct);
                TempData[error is null ? "CourseStatus" : "CourseError"] = error switch
                {
                    null => "Course removed.",
                    "This course is referenced by other records and cannot be deleted." =>
                        "This course has enrollments, chats, or deadlines and cannot be removed.",
                    _ => error
                };
                return RedirectToAction(nameof(Index), new { institutionId, semesterId });
            }, ct);

        private async Task<IActionResult> ShowAsync(string session, IReadOnlyList<CourseDto> courses,
            int? institutionId, int? semesterId, int? editId, AdminCourseForm? form, CancellationToken ct,
            IReadOnlyList<SemesterDto>? semesters = null)
        {
            var institutions = await _api.GetAdminInstitutionsAsync(session, ct);
            semesters ??= await _api.GetAdminSemestersAsync(session, ct);
            var filterSemester = semesters.FirstOrDefault(term => term.Id == semesterId &&
                (!institutionId.HasValue || term.InstitutionId == institutionId));
            var visible = courses.Where(course => (!institutionId.HasValue || course.InstitutionId == institutionId)
                && (filterSemester is null || course.SemesterId == filterSemester.Id))
                .OrderBy(course => course.Code).ThenBy(course => course.Id).ToArray();
            return View(nameof(Index), new AdminCoursesPage(institutions, semesters, visible, institutionId,
                filterSemester?.Id, editId, form ?? new AdminCourseForm
                {
                    InstitutionId = institutionId ?? 0, SemesterId = filterSemester?.Id ?? 0
                }));
        }

        private async Task<IActionResult> WithAdminAsync(
            Func<string, IReadOnlyList<CourseDto>, Task<IActionResult>> action, CancellationToken ct)
        {
            var session = await MvcApiSession.ReadAsync(HttpContext.Session, ct);
            if (session is null)
            {
                return RedirectToAction(nameof(AccountController.Login), "Account");
            }
            try
            {
                // This API route requires the Admin role, including before showing invalid form data.
                var courses = await _api.GetAdminCoursesAsync(session, ct);
                ViewData["CourseAdminAuthorized"] = true;
                return await action(session, courses);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(AccountController.Login), "Account");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(403, "Administrator access is required.");
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or FormatException
                || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                return StatusCode(503, "Course administration is temporarily unavailable.");
            }
        }
    }
}
