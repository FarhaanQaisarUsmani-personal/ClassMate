using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface IInstitutionService
    {
        Task<IReadOnlyList<InstitutionDto>> ListAsync(CancellationToken ct = default);
        Task<InstitutionDto?> GetAsync(int id, CancellationToken ct = default);
        Task<InstitutionDto> CreateAsync(InstitutionRequest request, CancellationToken ct = default);
        Task<InstitutionDto?> UpdateAsync(int id, InstitutionRequest request, CancellationToken ct = default);
        Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    }
}
