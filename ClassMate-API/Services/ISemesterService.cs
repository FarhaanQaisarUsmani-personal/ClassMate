using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface ISemesterService
    {
        Task<IReadOnlyList<SemesterDto>> ListAsync(CancellationToken ct = default);
        Task<SemesterDto?> GetAsync(int id, CancellationToken ct = default);
        Task<SemesterDto> CreateAsync(SemesterRequest request, CancellationToken ct = default);
        Task<SemesterDto?> UpdateAsync(int id, SemesterRequest request, CancellationToken ct = default);
        Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    }
}
