using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public enum DisableUserResult { Disabled, Missing, Forbidden, Conflict }

    public class AdminUserService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _users;

        public AdminUserService(AppDbContext context, UserManager<ApplicationUser> users)
        {
            _context = context;
            _users = users;
        }

        public async Task<IReadOnlyList<AdminUserDto>> ListAsync(CancellationToken ct)
        {
            var accounts = await _context.Users.AsNoTracking().OrderBy(user => user.Email).ThenBy(user => user.Id)
                .Select(user => new
                {
                    user.Id, user.DisplayName, user.Email, InstitutionName = user.Institution.Name,
                    user.LockoutEnd
                }).ToListAsync(ct);
            var memberships = await (from membership in _context.UserRoles
                                     join role in _context.Roles on membership.RoleId equals role.Id
                                     where role.Name != null
                                     orderby role.Name
                                     select new { membership.UserId, Name = role.Name! }).ToListAsync(ct);
            var roles = memberships.ToLookup(item => item.UserId, item => item.Name);
            return accounts.Select(user => new AdminUserDto(user.Id, user.DisplayName, user.Email,
                user.InstitutionName, roles[user.Id].ToArray(), user.LockoutEnd == DisabledAccount.LockoutEnd)).ToArray();
        }

        public async Task<DisableUserResult> DisableAsync(string currentUserId, string targetId, CancellationToken ct)
        {
            if (currentUserId == targetId)
            {
                return DisableUserResult.Forbidden;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            var target = await _users.FindByIdAsync(targetId);
            if (target is null)
            {
                return DisableUserResult.Missing;
            }
            if (!await _users.IsInRoleAsync(target, ApplicationRoles.Student)
                || await _users.IsInRoleAsync(target, ApplicationRoles.Admin))
            {
                return DisableUserResult.Forbidden;
            }
            if (DisabledAccount.IsDisabled(target))
            {
                return DisableUserResult.Disabled;
            }

            target.LockoutEnabled = true;
            target.LockoutEnd = DisabledAccount.LockoutEnd;
            // Persist the disable and stamp change together without removing any user data.
            var result = await _users.UpdateSecurityStampAsync(target);
            if (!result.Succeeded)
            {
                return DisableUserResult.Conflict;
            }
            await transaction.CommitAsync(ct);
            return DisableUserResult.Disabled;
        }
    }
}
