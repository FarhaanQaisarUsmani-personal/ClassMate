using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class CourseService : ICourseService
    {
        private readonly AppDbContext _context;

        public CourseService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<CourseDto>> ListAsync(CancellationToken ct = default)
        {
            return await _context.Courses.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new CourseDto
                {
                    Id = x.Id,
                    InstitutionId = x.InstitutionId,
                    SemesterId = x.SemesterId,
                    Code = x.Code,
                    Title = x.Title
                }).ToListAsync(ct);
        }

        public async Task<CourseDto?> GetAsync(int id, CancellationToken ct = default)
        {
            return await _context.Courses.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new CourseDto
                {
                    Id = x.Id,
                    InstitutionId = x.InstitutionId,
                    SemesterId = x.SemesterId,
                    Code = x.Code,
                    Title = x.Title
                }).FirstOrDefaultAsync(ct);
        }

        public async Task<CourseDto> CreateAsync(CourseRequest request, CancellationToken ct = default)
        {
            await ValidateAsync(request, 0, ct);
            var entity = new Course();
            Apply(entity, request);
            _context.Courses.Add(entity);
            await SaveAsync(ct);
            return (await GetAsync(entity.Id, ct))!;
        }

        public async Task<CourseDto?> UpdateAsync(int id, CourseRequest request, CancellationToken ct = default)
        {
            var entity = await _context.Courses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return null;
            }
            await ValidateAsync(request, id, ct);
            if (entity.InstitutionId != request.InstitutionId || entity.SemesterId != request.SemesterId)
            {
                throw new ArgumentException("Institution and semester cannot be changed; create a new offering instead.");
            }
            Apply(entity, request);
            await SaveAsync(ct);
            return await GetAsync(id, ct);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            var entity = await _context.Courses.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (entity == null)
            {
                return false;
            }
            if (await _context.Enrollments.AnyAsync(x => x.CourseId == id, ct) ||
                await _context.Deadlines.AnyAsync(x => x.CourseId == id, ct) ||
                await _context.Conversations.AnyAsync(x => x.CourseId == id, ct))
            {
                throw new InvalidOperationException("This course is referenced by other records and cannot be deleted.");
            }
            _context.Courses.Remove(entity);
            await SaveAsync(ct);
            return true;
        }

        private async Task ValidateAsync(CourseRequest request, int id, CancellationToken ct)
        {
            RequestValidation.Validate(request);
            if (!await _context.Semesters.AnyAsync(x => x.Id == request.SemesterId && x.InstitutionId == request.InstitutionId, ct))
            {
                throw new ArgumentException("Semester must belong to the institution.");
            }
            string code = request.Code.Trim().ToUpperInvariant();
            if (await _context.Courses.AnyAsync(x => x.InstitutionId == request.InstitutionId && x.SemesterId == request.SemesterId && x.Code == code && x.Id != id, ct))
            {
                throw new InvalidOperationException("This course code already exists in the semester.");
            }
        }

        private static void Apply(Course entity, CourseRequest request)
        {
            entity.InstitutionId = request.InstitutionId;
            entity.SemesterId = request.SemesterId;
            entity.Code = RequestValidation.Text(request.Code).ToUpperInvariant();
            entity.Title = RequestValidation.Text(request.Title);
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
