using System.ComponentModel.DataAnnotations;
using System.Security.Authentication;
using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Route("api/deadlines")]
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class DeadlineController : ControllerBase
    {
        private readonly IDeadlineService _service;

        public DeadlineController(IDeadlineService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<DeadlineDto>>> List([FromQuery] int semesterId, [FromQuery] string scope = "personal", CancellationToken ct = default)
        {
            try
            {
                var result = await _service.ListAsync(semesterId, scope, ct);
                return Ok(result);
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpPost]
        public async Task<ActionResult<DeadlineDto>> Create(DeadlineRequest request, CancellationToken ct = default)
        {
            try
            {
                var result = await _service.CreateAsync(request, ct);
                return CreatedAtAction(nameof(List), new { semesterId = result.SemesterId, scope = result.Scope }, result);
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<DeadlineDto>> Update(int id, DeadlineRequest request, CancellationToken ct = default)
        {
            try
            {
                var result = await _service.UpdateAsync(id, request, ct);
                if (result == null)
                {
                    return NotFound();
                }
                return Ok(result);
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
        {
            try
            {
                var result = await _service.DeleteAsync(id, ct);
                if (!result)
                {
                    return NotFound();
                }
                return NoContent();
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }
    }
}
