using System.Security.Authentication;
using ClassMate_API.Data;
using ClassMate_API.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    // Joseph's dropdowns use these reads; administration endpoints remain Admin-only.
    public class CatalogService : ICatalogService
    {
        private readonly AppDbContext _context;
        private readonly IRequestUser _currentUser;

        public CatalogService(AppDbContext context, IRequestUser currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<InstitutionDto> GetInstitutionAsync(CancellationToken ct = default)
        {
            int institutionId = await GetInstitutionIdAsync(ct);
            return await _context.Institutions.AsNoTracking().Where(x => x.Id == institutionId)
                .Select(x => new InstitutionDto { Id = x.Id, Name = x.Name, MaxCourseEnrollment = x.MaxCourseEnrollment })
                .SingleAsync(ct);
        }

        public async Task<List<SemesterDto>> GetSemestersAsync(CancellationToken ct = default)
        {
            int institutionId = await GetInstitutionIdAsync(ct);
            return await _context.Semesters.AsNoTracking().Where(x => x.InstitutionId == institutionId)
                .OrderBy(x => x.StartDate).Select(x => new SemesterDto
                {
                    Id = x.Id, InstitutionId = x.InstitutionId, Name = x.Name,
                    StartDate = x.StartDate, EndDate = x.EndDate
                }).ToListAsync(ct);
        }

        public async Task<List<CourseDto>> GetCoursesAsync(int semesterId, CancellationToken ct = default)
        {
            int institutionId = await GetInstitutionIdAsync(ct);
            if (!await _context.Semesters.AnyAsync(x => x.Id == semesterId && x.InstitutionId == institutionId, ct))
            {
                throw new ArgumentException("Semester must belong to your institution.");
            }
            return await _context.Courses.AsNoTracking()
                .Where(x => x.InstitutionId == institutionId && x.SemesterId == semesterId)
                .OrderBy(x => x.Code).Select(x => new CourseDto
                {
                    Id = x.Id, InstitutionId = x.InstitutionId, SemesterId = x.SemesterId,
                    Code = x.Code, Title = x.Title
                }).ToListAsync(ct);
        }

        private async Task<int> GetInstitutionIdAsync(CancellationToken ct)
        {
            string userId = _currentUser.Id;
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, ct);
            if (user == null)
            {
                throw new AuthenticationException("Authenticated account does not exist.");
            }
            return user.InstitutionId;
        }
    }
}
