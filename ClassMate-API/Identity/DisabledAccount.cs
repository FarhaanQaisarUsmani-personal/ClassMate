using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace ClassMate_API.Identity
{
    internal static class DisabledAccount
    {
        // Identity's temporary lockouts use finite expiry dates; this value denotes an admin disable.
        public static readonly DateTimeOffset LockoutEnd = DateTimeOffset.MaxValue;

        public static bool IsDisabled(ApplicationUser user) => user.LockoutEnd == LockoutEnd;

        public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = context.Principal is null ? null : await users.GetUserAsync(context.Principal);
            if (user is null || IsDisabled(user))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                return;
            }
            await SecurityStampValidator.ValidatePrincipalAsync(context);
        }
    }
}
