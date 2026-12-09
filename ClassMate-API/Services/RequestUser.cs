using System.Security.Authentication;
using System.Security.Claims;
using ClassMate_API.Identity;

namespace ClassMate_API.Services
{
    // Identity supplies NameIdentifier and role claims after a real sign-in.
    public class RequestUser : IRequestUser
    {
        private readonly IHttpContextAccessor _accessor;

        public RequestUser(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        public string Id
        {
            get
            {
                var principal = _accessor.HttpContext?.User;
                if (principal?.Identity?.IsAuthenticated != true)
                {
                    throw new AuthenticationException("Authentication is required.");
                }
                string? id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrWhiteSpace(id))
                {
                    throw new AuthenticationException("The authenticated Identity principal must contain a user ID.");
                }
                return id;
            }
        }

        public bool IsAdmin
        {
            get { return _accessor.HttpContext?.User.IsInRole(ApplicationRoles.Admin) == true; }
        }
    }
}
