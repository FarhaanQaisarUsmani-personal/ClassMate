using ClassMate_API.DTOs;

namespace ClassMate_API.Services;

public interface IDeadlineService
{
    Task<IReadOnlyList<DeadlineDto>> ListAsync(int semesterId, string scope, CancellationToken ct = default);
    Task<DeadlineDto> CreateAsync(DeadlineRequest request, CancellationToken ct = default);
    Task<DeadlineDto?> UpdateAsync(int id, DeadlineRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
