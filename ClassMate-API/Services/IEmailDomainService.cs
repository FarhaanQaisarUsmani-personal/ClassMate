using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface IEmailDomainService
    {
        Task<IReadOnlyList<EmailDomainDto>> ListAsync(CancellationToken ct = default);
        Task<EmailDomainDto?> GetAsync(int id, CancellationToken ct = default);
        Task<EmailDomainDto> CreateAsync(EmailDomainRequest request, CancellationToken ct = default);
        Task<EmailDomainDto?> UpdateAsync(int id, EmailDomainRequest request, CancellationToken ct = default);
        Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    }
}
