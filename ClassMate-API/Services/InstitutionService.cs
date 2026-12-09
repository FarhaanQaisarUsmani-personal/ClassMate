using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class InstitutionService : IInstitutionService
    {
        private readonly AppDbContext _context;

        public InstitutionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<InstitutionDto>> ListAsync(CancellationToken ct = default)
        {
            return await _context.Institutions.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new InstitutionDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    MaxCourseEnrollment = x.MaxCourseEnrollment
                }).ToListAsync(ct);
        }

        public async Task<InstitutionDto?> GetAsync(int id, CancellationToken ct = default)
        {
            return await _context.Institutions.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new InstitutionDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    MaxCourseEnrollment = x.MaxCourseEnrollment
                }).FirstOrDefaultAsync(ct);
        }

        public async Task<InstitutionDto> CreateAsync(InstitutionRequest request, CancellationToken ct = default)
        {
            await ValidateAsync(request, 0, ct);
            var entity = new Institution();
            Apply(entity, request);
            _context.Institutions.Add(entity);
            await SaveAsync(ct);
            return (await GetAsync(entity.Id, ct))!;
        }

        public async Task<InstitutionDto?> UpdateAsync(int id, InstitutionRequest request, CancellationToken ct = default)
        {
            var entity = await _context.Institutions.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return null;
            }
            await ValidateAsync(request, id, ct);

            Apply(entity, request);
            await SaveAsync(ct);
            return await GetAsync(id, ct);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            var entity = await _context.Institutions.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return false;
            }
            if (await _context.Users.AnyAsync(x => x.InstitutionId == id, ct) ||
                await _context.InstitutionEmailDomains.AnyAsync(x => x.InstitutionId == id, ct) ||
                await _context.Semesters.AnyAsync(x => x.InstitutionId == id, ct) ||
                await _context.Courses.AnyAsync(x => x.InstitutionId == id, ct) ||
                await _context.Conversations.AnyAsync(x => x.InstitutionId == id, ct))
            {
                throw new InvalidOperationException("This institution is referenced by other records and cannot be deleted.");
            }
            _context.Institutions.Remove(entity);
            await SaveAsync(ct);
            return true;
        }

        private async Task ValidateAsync(InstitutionRequest request, int id, CancellationToken ct)
        {
            RequestValidation.Validate(request);

            string name = request.Name.Trim();
            if (await _context.Institutions.AnyAsync(x => x.Name == name && x.Id != id, ct))
            {
                throw new InvalidOperationException("An institution with this name already exists.");
            }
        }

        private static void Apply(Institution entity, InstitutionRequest request)
        {
            entity.Name = RequestValidation.Text(request.Name);
            entity.MaxCourseEnrollment = request.MaxCourseEnrollment;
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
