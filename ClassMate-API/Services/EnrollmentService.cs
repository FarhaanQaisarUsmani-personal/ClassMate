using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Models;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public enum EnrollmentResult { Enrolled, Unavailable, AlreadyEnrolled, LimitReached }

    public class EnrollmentService : IEnrollmentService
    {
        private readonly AppDbContext _context;

        public EnrollmentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<CourseDto>?> ListAsync(string userId, int semesterId, CancellationToken ct)
        {
            var validSemester = await _context.Semesters.AnyAsync(semester => semester.Id == semesterId
                && _context.Users.Any(user => user.Id == userId && user.InstitutionId == semester.InstitutionId), ct);
            if (!validSemester)
            {
                return null;
            }

            return await _context.Enrollments.AsNoTracking()
                .Where(enrollment => enrollment.UserId == userId && enrollment.SemesterId == semesterId)
                .OrderBy(enrollment => enrollment.Course.Code)
                .Select(enrollment => new CourseDto
                {
                    Id = enrollment.CourseId,
                    InstitutionId = enrollment.InstitutionId,
                    SemesterId = enrollment.SemesterId,
                    Code = enrollment.Course.Code,
                    Title = enrollment.Course.Title
                }).ToListAsync(ct);
        }

        public async Task<EnrollmentResult> EnrollAsync(string userId, int courseId, CancellationToken ct)
        {
            // SQLite acquires its writer lock before these reads, so the count and insert are serialized.
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            var course = await _context.Courses.AsNoTracking()
                .Where(course => course.Id == courseId && _context.Users.Any(user =>
                    user.Id == userId && user.InstitutionId == course.InstitutionId))
                .Select(course => new { course.InstitutionId, course.SemesterId, course.Institution.MaxCourseEnrollment })
                .SingleOrDefaultAsync(ct);
            if (course is null)
            {
                return EnrollmentResult.Unavailable;
            }

            var semesterEnrollments = _context.Enrollments.Where(enrollment =>
                enrollment.UserId == userId && enrollment.SemesterId == course.SemesterId);
            if (await semesterEnrollments.AnyAsync(enrollment => enrollment.CourseId == courseId, ct))
            {
                return EnrollmentResult.AlreadyEnrolled;
            }
            if (await semesterEnrollments.CountAsync(ct) >= course.MaxCourseEnrollment)
            {
                return EnrollmentResult.LimitReached;
            }

            _context.Enrollments.Add(new Enrollment
            {
                UserId = userId,
                CourseId = courseId,
                InstitutionId = course.InstitutionId,
                SemesterId = course.SemesterId
            });
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return EnrollmentResult.Enrolled;
        }

        public async Task<bool> WithdrawAsync(string userId, int courseId, CancellationToken ct) =>
            await _context.Enrollments.Where(enrollment => enrollment.UserId == userId && enrollment.CourseId == courseId)
                .ExecuteDeleteAsync(ct) != 0;
    }
}
