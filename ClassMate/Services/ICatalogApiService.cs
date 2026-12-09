using ClassMate.Models;

namespace ClassMate.Services
{
    public interface ICatalogApiService
    {
        Task<InstitutionDto?> GetInstitutionAsync(CancellationToken ct = default);
        Task<List<SemesterDto>> GetSemestersAsync(CancellationToken ct = default);
        Task<List<CourseDto>> GetCoursesAsync(int semesterId, CancellationToken ct = default);
    }
}
