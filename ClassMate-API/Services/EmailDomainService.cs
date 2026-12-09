using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class EmailDomainService : IEmailDomainService
    {
        private readonly AppDbContext _context;

        public EmailDomainService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<EmailDomainDto>> ListAsync(CancellationToken ct = default)
        {
            return await _context.InstitutionEmailDomains.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new EmailDomainDto
                {
                    Id = x.Id,
                    InstitutionId = x.InstitutionId,
                    Domain = x.Domain
                }).ToListAsync(ct);
        }

        public async Task<EmailDomainDto?> GetAsync(int id, CancellationToken ct = default)
        {
            return await _context.InstitutionEmailDomains.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new EmailDomainDto
                {
                    Id = x.Id,
                    InstitutionId = x.InstitutionId,
                    Domain = x.Domain
                }).FirstOrDefaultAsync(ct);
        }

        public async Task<EmailDomainDto> CreateAsync(EmailDomainRequest request, CancellationToken ct = default)
        {
            await ValidateAsync(request, 0, ct);
            var entity = new InstitutionEmailDomain();
            Apply(entity, request);
            _context.InstitutionEmailDomains.Add(entity);
            await SaveAsync(ct);
            return (await GetAsync(entity.Id, ct))!;
        }

        public async Task<EmailDomainDto?> UpdateAsync(int id, EmailDomainRequest request, CancellationToken ct = default)
        {
            var entity = await _context.InstitutionEmailDomains.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return null;
            }
            await ValidateAsync(request, id, ct);
            if (entity.InstitutionId != request.InstitutionId)
            {
                throw new ArgumentException("Institution cannot be changed; create a new record instead.");
            }
            Apply(entity, request);
            await SaveAsync(ct);
            return await GetAsync(id, ct);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            var entity = await _context.InstitutionEmailDomains.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return false;
            }
            _context.InstitutionEmailDomains.Remove(entity);
            await SaveAsync(ct);
            return true;
        }

        private async Task ValidateAsync(EmailDomainRequest request, int id, CancellationToken ct)
        {
            RequestValidation.Validate(request);
            if (!await _context.Institutions.AnyAsync(x => x.Id == request.InstitutionId, ct))
            {
                throw new ArgumentException("Institution does not exist.");
            }
            string domain = request.Domain.ToLowerInvariant();
            if (await _context.InstitutionEmailDomains.AnyAsync(x => x.Domain == domain && x.Id != id, ct))
            {
                throw new InvalidOperationException("This approved domain already exists.");
            }
        }

        private static void Apply(InstitutionEmailDomain entity, EmailDomainRequest request)
        {
            entity.InstitutionId = request.InstitutionId;
            entity.Domain = request.Domain.ToLowerInvariant();
        }

        private async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqlite && sqlite.SqliteErrorCode == 19)
            {
                // Unique/FK/check constraints remain authoritative if concurrent requests race.
                throw new InvalidOperationException("The change conflicts with an existing or referenced record.", ex);
            }
        }
    }
}
