using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface ICatalogService
    {
        Task<InstitutionDto> GetInstitutionAsync(CancellationToken ct = default);
        Task<List<SemesterDto>> GetSemestersAsync(CancellationToken ct = default);
        Task<List<CourseDto>> GetCoursesAsync(int semesterId, CancellationToken ct = default);
    }
}
