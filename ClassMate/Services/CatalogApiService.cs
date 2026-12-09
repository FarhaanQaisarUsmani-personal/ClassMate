using ClassMate.Models;

namespace ClassMate.Services
{
    public class CatalogApiService : ICatalogApiService
    {
        private readonly HttpClient _httpClient;

        public CatalogApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // TODO (Farhaan): add an authenticated per-user API handoff before Joseph connects the UI.
        // Keep 401/403 failures visible; an unavailable authenticated result is not an empty dropdown.
        public async Task<InstitutionDto?> GetInstitutionAsync(CancellationToken ct = default)
        {
            return await _httpClient.GetFromJsonAsync<InstitutionDto>("api/catalog/institution", ct);
        }

        public async Task<List<SemesterDto>> GetSemestersAsync(CancellationToken ct = default)
        {
            return await _httpClient.GetFromJsonAsync<List<SemesterDto>>("api/catalog/semesters", ct)
                ?? new List<SemesterDto>();
        }

        public async Task<List<CourseDto>> GetCoursesAsync(int semesterId, CancellationToken ct = default)
        {
            return await _httpClient.GetFromJsonAsync<List<CourseDto>>($"api/catalog/courses?semesterId={semesterId}", ct)
                ?? new List<CourseDto>();
        }
    }
}
