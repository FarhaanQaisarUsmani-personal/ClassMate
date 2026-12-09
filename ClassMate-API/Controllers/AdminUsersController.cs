using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Authorize(Policy = ApplicationRoles.Admin)]
    [Route("api/admin/users")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminUsersController : ControllerBase
    {
        private readonly AdminUserService _users;
        private readonly IRequestUser _currentUser;

        public AdminUsersController(AdminUserService users, IRequestUser currentUser)
        {
            _users = users;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AdminUserDto>>> List(CancellationToken ct) =>
            Ok(await _users.ListAsync(ct));

        [HttpPost("{id}/disable")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Disable(string id, CancellationToken ct)
        {
            var result = await _users.DisableAsync(_currentUser.Id, id, ct);
            return result switch
            {
                DisableUserResult.Disabled => NoContent(),
                DisableUserResult.Missing => NotFound(),
                DisableUserResult.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden,
                    title: "Only Student accounts without the Admin role can be disabled. You cannot disable your own account."),
                _ => Problem(statusCode: StatusCodes.Status409Conflict,
                    title: "The account could not be disabled. Reload and try again.")
            };
        }
    }
}
