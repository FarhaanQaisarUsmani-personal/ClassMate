using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface ICourseService
    {
        Task<IReadOnlyList<CourseDto>> ListAsync(CancellationToken ct = default);
        Task<CourseDto?> GetAsync(int id, CancellationToken ct = default);
        Task<CourseDto> CreateAsync(CourseRequest request, CancellationToken ct = default);
        Task<CourseDto?> UpdateAsync(int id, CourseRequest request, CancellationToken ct = default);
        Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    }
}
