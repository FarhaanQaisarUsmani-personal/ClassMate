using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAntiforgery _antiforgery;
        private readonly RegistrationService _registration;

        public AuthController(IAntiforgery antiforgery, RegistrationService registration)
        {
            _antiforgery = antiforgery;
            _registration = registration;
        }

        [HttpGet("registration-antiforgery")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult RegistrationAntiforgery()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new { requestToken = tokens.RequestToken, headerName = tokens.HeaderName });
        }

        [HttpPost("register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        {
            var result = await _registration.RegisterAsync(request, ct);
            if (result.Succeeded)
            {
                return StatusCode(StatusCodes.Status201Created);
            }

            var status = StatusCodes.Status400BadRequest;
            foreach (var error in result.Errors)
            {
                if (error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName))
                {
                    status = StatusCodes.Status409Conflict;
                    ModelState.AddModelError(nameof(request.Email), "An account already uses this email address.");
                }
                else if (error.Code is "UnapprovedDomain" or nameof(IdentityErrorDescriber.InvalidEmail)
                    or nameof(IdentityErrorDescriber.InvalidUserName))
                {
                    ModelState.AddModelError(nameof(request.Email), error.Description);
                }
                else
                {
                    var field = error.Code.StartsWith("Password", StringComparison.Ordinal) ? nameof(request.Password) : "";
                    ModelState.AddModelError(field, error.Description);
                }
            }

            return ValidationProblem(statusCode: status, modelStateDictionary: ModelState);
        }
    }
}
