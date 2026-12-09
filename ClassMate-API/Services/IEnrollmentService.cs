using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface IEnrollmentService
    {
        Task<List<CourseDto>?> ListAsync(string userId, int semesterId, CancellationToken ct);
        Task<EnrollmentResult> EnrollAsync(string userId, int courseId, CancellationToken ct);
        Task<bool> WithdrawAsync(string userId, int courseId, CancellationToken ct);
    }
}
