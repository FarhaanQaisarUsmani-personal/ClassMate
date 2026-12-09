using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class SemesterService : ISemesterService
    {
        private readonly AppDbContext _context;

        public SemesterService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<SemesterDto>> ListAsync(CancellationToken ct = default)
        {
            return await _context.Semesters.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new SemesterDto
                {
                    Id = x.Id,
                    InstitutionId = x.InstitutionId,
                    Name = x.Name,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate
                }).ToListAsync(ct);
        }

        public async Task<SemesterDto?> GetAsync(int id, CancellationToken ct = default)
        {
            return await _context.Semesters.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new SemesterDto
                {
                    Id = x.Id,
                    InstitutionId = x.InstitutionId,
                    Name = x.Name,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate
                }).FirstOrDefaultAsync(ct);
        }

        public async Task<SemesterDto> CreateAsync(SemesterRequest request, CancellationToken ct = default)
        {
            await ValidateAsync(request, 0, ct);
            var entity = new Semester();
            Apply(entity, request);
            _context.Semesters.Add(entity);
            await SaveAsync(ct);
            return (await GetAsync(entity.Id, ct))!;
        }

        public async Task<SemesterDto?> UpdateAsync(int id, SemesterRequest request, CancellationToken ct = default)
        {
            var entity = await _context.Semesters.FirstOrDefaultAsync(x => x.Id == id, ct);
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
            var entity = await _context.Semesters.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return false;
            }
            if (await _context.Courses.AnyAsync(x => x.SemesterId == id, ct) ||
                await _context.Deadlines.AnyAsync(x => x.SemesterId == id, ct))
            {
                throw new InvalidOperationException("This semester is referenced by other records and cannot be deleted.");
            }
            _context.Semesters.Remove(entity);
            await SaveAsync(ct);
            return true;
        }

        private async Task ValidateAsync(SemesterRequest request, int id, CancellationToken ct)
        {
            RequestValidation.Validate(request);
            if (request.StartDate == default || request.EndDate < request.StartDate)
            {
                throw new ArgumentException("Valid semester dates in order are required.");
            }
            if (!await _context.Institutions.AnyAsync(x => x.Id == request.InstitutionId, ct))
            {
                throw new ArgumentException("Institution does not exist.");
            }
            string name = request.Name.Trim();
            if (await _context.Semesters.AnyAsync(x => x.InstitutionId == request.InstitutionId && x.Name == name && x.Id != id, ct))
            {
                throw new InvalidOperationException("This semester already exists for the institution.");
            }
        }

        private static void Apply(Semester entity, SemesterRequest request)
        {
            entity.InstitutionId = request.InstitutionId;
            entity.Name = RequestValidation.Text(request.Name);
            entity.StartDate = request.StartDate;
            entity.EndDate = request.EndDate;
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
