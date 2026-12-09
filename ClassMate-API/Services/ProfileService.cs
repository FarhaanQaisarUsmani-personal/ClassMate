using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class ProfileService(AppDbContext context, UserManager<ApplicationUser> users)
    {
        public Task<ProfileDto?> GetAsync(string userId, CancellationToken ct) =>
            context.Users.AsNoTracking().Where(user => user.Id == userId)
                .Select(user => new ProfileDto(user.Id, user.DisplayName, user.Email,
                    user.InstitutionId, user.Institution.Name))
                .SingleOrDefaultAsync(ct);

        public async Task<IdentityResult?> UpdateDisplayNameAsync(string userId, string displayName)
        {
            var user = await users.FindByIdAsync(userId);
            if (user is null)
            {
                return null;
            }
            user.DisplayName = displayName.Trim();
            return await users.UpdateAsync(user);
        }
    }
}
