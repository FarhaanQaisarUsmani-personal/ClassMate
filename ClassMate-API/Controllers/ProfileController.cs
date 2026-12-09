using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/profile/me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class ProfileController : ControllerBase
    {
        private readonly IRequestUser _currentUser;
        private readonly ProfileService _profiles;

        public ProfileController(IRequestUser currentUser, ProfileService profiles)
        {
            _currentUser = currentUser;
            _profiles = profiles;
        }

        [HttpGet]
        public async Task<ActionResult<ProfileDto>> Get(CancellationToken ct)
        {
            var profile = await _profiles.GetAsync(_currentUser.Id, ct);
            return profile is null ? Unauthorized() : Ok(profile);
        }

        [HttpPut]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(UpdateProfileRequest request)
        {
            var result = await _profiles.UpdateDisplayNameAsync(_currentUser.Id, request.DisplayName);
            if (result is null)
            {
                return Unauthorized();
            }
            if (!result.Succeeded)
            {
                return Problem(title: "The profile could not be saved. Reload and try again.",
                    statusCode: StatusCodes.Status409Conflict);
            }
            return NoContent();
        }
    }
}
