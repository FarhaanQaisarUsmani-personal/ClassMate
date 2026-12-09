using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Authorize(Policy = ApplicationRoles.Student)]
    [Route("api/enrollments")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class EnrollmentsController : ControllerBase
    {
        private readonly IEnrollmentService _enrollments;
        private readonly IRequestUser _currentUser;

        public EnrollmentsController(IEnrollmentService enrollments, IRequestUser currentUser)
        {
            _enrollments = enrollments;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<ActionResult<List<CourseDto>>> List([FromQuery] int semesterId, CancellationToken ct)
        {
            var courses = await _enrollments.ListAsync(_currentUser.Id, semesterId, ct);
            return courses is null ? NotFound() : Ok(courses);
        }

        [HttpPost("{courseId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int courseId, CancellationToken ct)
        {
            return (await _enrollments.EnrollAsync(_currentUser.Id, courseId, ct)) switch
            {
                EnrollmentResult.Enrolled => NoContent(),
                EnrollmentResult.Unavailable => NotFound(),
                EnrollmentResult.AlreadyEnrolled => Problem(title: "You are already enrolled in this course.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Problem(title: "You have reached your institution's course limit for this semester.",
                    statusCode: StatusCodes.Status409Conflict)
            };
        }

        [HttpDelete("{courseId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int courseId, CancellationToken ct) =>
            await _enrollments.WithdrawAsync(_currentUser.Id, courseId, ct) ? NoContent() : NotFound();
    }
}
