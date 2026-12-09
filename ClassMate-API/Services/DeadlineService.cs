using System.Security.Authentication;
using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class DeadlineService : IDeadlineService
    {
        private readonly AppDbContext _context;
        private readonly IRequestUser _currentUser;

        public DeadlineService(AppDbContext context, IRequestUser currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<IReadOnlyList<DeadlineDto>> ListAsync(int semesterId, string scope, CancellationToken ct = default)
        {
            if (semesterId < 1 || (scope != "personal" && scope != "course"))
            {
                throw new ArgumentException("A positive semesterId and scope personal or course are required.");
            }
            var user = await GetUserAsync(ct);
            await ValidateSemesterAsync(semesterId, user.InstitutionId, ct);
            var query = _context.Deadlines.AsNoTracking()
                .Where(x => x.SemesterId == semesterId && x.InstitutionId == user.InstitutionId);
            if (scope == "personal")
            {
                query = query.Where(x => x.CourseId == null && x.OwnerId == user.Id);
            }
            else
            {
                // TODO (Joseph): your enrollment service supplies the rows used by this visibility rule.
                bool isAdmin = _currentUser.IsAdmin;
                query = query.Where(x => x.CourseId != null && (isAdmin ||
                    _context.Enrollments.Any(e => e.UserId == user.Id && e.CourseId == x.CourseId)));
            }
            return await query.OrderBy(x => x.DueAtUtc).ThenBy(x => x.Id)
                .Select(x => new DeadlineDto
                {
                    Id = x.Id, SemesterId = x.SemesterId,
                    Scope = x.CourseId == null ? "personal" : "course",
                    CourseId = x.CourseId, Title = x.Title, Description = x.Description,
                    DueAtUtc = x.DueAtUtc, CreatedAtUtc = x.CreatedAtUtc, UpdatedAtUtc = x.UpdatedAtUtc
                }).ToListAsync(ct);
        }

        public async Task<DeadlineDto> CreateAsync(DeadlineRequest request, CancellationToken ct = default)
        {
            var user = await GetUserAsync(ct);
            await ValidateRequestAsync(request, user.InstitutionId, ct);
            var deadline = new Deadline
            {
                InstitutionId = user.InstitutionId, OwnerId = user.Id,
                SemesterId = request.SemesterId, CourseId = request.CourseId
            };
            Apply(deadline, request);
            _context.Deadlines.Add(deadline);
            await SaveAsync(ct);
            return Map(deadline);
        }

        public async Task<DeadlineDto?> UpdateAsync(int id, DeadlineRequest request, CancellationToken ct = default)
        {
            var user = await GetUserAsync(ct);
            var deadline = await FindEditableAsync(id, user, ct);
            if (deadline == null)
            {
                return null;
            }
            await ValidateRequestAsync(request, user.InstitutionId, ct);
            // Keep the audience stable. A new semester or course needs a new deadline.
            if (deadline.CourseId != request.CourseId || deadline.SemesterId != request.SemesterId)
            {
                throw new ArgumentException("Course, scope and semester cannot be changed; create a new deadline instead.");
            }
            Apply(deadline, request);
            await SaveAsync(ct);
            return Map(deadline);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            var user = await GetUserAsync(ct);
            var deadline = await FindEditableAsync(id, user, ct);
            if (deadline == null)
            {
                return false;
            }
            _context.Deadlines.Remove(deadline);
            await SaveAsync(ct);
            return true;
        }

        private async Task<Deadline?> FindEditableAsync(int id, ApplicationUser user, CancellationToken ct)
        {
            // A guessed ID must not reveal another institution's or another owner's personal deadline.
            var deadline = await _context.Deadlines.FirstOrDefaultAsync(x => x.Id == id &&
                x.InstitutionId == user.InstitutionId && (x.CourseId != null || x.OwnerId == user.Id), ct);
            if (deadline != null && deadline.CourseId != null && !_currentUser.IsAdmin)
            {
                throw new UnauthorizedAccessException("Course-wide deadlines require Admin access.");
            }
            return deadline;
        }

        private async Task ValidateRequestAsync(DeadlineRequest request, int institutionId, CancellationToken ct)
        {
            RequestValidation.Validate(request);
            if (request.DueAtUtc.Kind != DateTimeKind.Utc || request.DueAtUtc == default)
            {
                throw new ArgumentException("DueAtUtc must be a valid UTC timestamp ending in Z.");
            }
            if ((request.Scope == "course" && request.CourseId == null) ||
                (request.Scope == "personal" && request.CourseId != null))
            {
                throw new ArgumentException("Course scope requires CourseId; personal scope requires null CourseId.");
            }
            await ValidateSemesterAsync(request.SemesterId, institutionId, ct);
            if (request.CourseId != null)
            {
                // Provisional team rule: Admin creates/edits course deadlines without needing student enrollment.
                if (!_currentUser.IsAdmin)
                {
                    throw new UnauthorizedAccessException("Course-wide deadlines require Admin access.");
                }
                if (!await _context.Courses.AnyAsync(x => x.Id == request.CourseId &&
                    x.SemesterId == request.SemesterId && x.InstitutionId == institutionId, ct))
                {
                    throw new ArgumentException("Course must belong to the selected semester and institution.");
                }
            }
        }

        private async Task ValidateSemesterAsync(int semesterId, int institutionId, CancellationToken ct)
        {
            if (!await _context.Semesters.AnyAsync(x => x.Id == semesterId && x.InstitutionId == institutionId, ct))
            {
                throw new ArgumentException("Semester must belong to your institution.");
            }
        }

        private async Task<ApplicationUser> GetUserAsync(CancellationToken ct)
        {
            string userId = _currentUser.Id;
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
            if (user == null)
            {
                throw new AuthenticationException("Authenticated account does not exist.");
            }
            return user;
        }

        private static void Apply(Deadline deadline, DeadlineRequest request)
        {
            deadline.Title = RequestValidation.Text(request.Title);
            deadline.Description = request.Description?.Trim();
            deadline.DueAtUtc = request.DueAtUtc;
            deadline.UpdatedAtUtc = DateTime.UtcNow;
        }

        private static DeadlineDto Map(Deadline deadline)
        {
            return new DeadlineDto
            {
                Id = deadline.Id, SemesterId = deadline.SemesterId,
                Scope = deadline.CourseId == null ? "personal" : "course",
                CourseId = deadline.CourseId, Title = deadline.Title, Description = deadline.Description,
                DueAtUtc = deadline.DueAtUtc, CreatedAtUtc = deadline.CreatedAtUtc, UpdatedAtUtc = deadline.UpdatedAtUtc
            };
        }

        private async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqlite && sqlite.SqliteErrorCode == 19)
            {
                throw new InvalidOperationException("The change conflicts with an existing or referenced record.", ex);
            }
        }
    }
}
