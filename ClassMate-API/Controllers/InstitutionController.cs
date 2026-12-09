using System.ComponentModel.DataAnnotations;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Route("api/institutions")]
    [Authorize(Roles = ApplicationRoles.Admin)]
    public class InstitutionController : ControllerBase
    {
        private readonly IInstitutionService _service;

        public InstitutionController(IInstitutionService service)
        {
            _service = service;
        }

        [AllowAnonymous]
        [HttpGet("registration-options")]
        public async Task<ActionResult<IReadOnlyList<RegistrationInstitutionDto>>> ListRegistrationOptions(
            CancellationToken ct = default)
        {
            var institutions = await _service.ListAsync(ct);
            return Ok(institutions.Select(institution => new RegistrationInstitutionDto(institution.Id, institution.Name)));
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<InstitutionDto>>> List(CancellationToken ct = default)
        {
            var results = await _service.ListAsync(ct);
            return Ok(results);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<InstitutionDto>> Get(int id, CancellationToken ct = default)
        {
            var result = await _service.GetAsync(id, ct);
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<InstitutionDto>> Create(InstitutionRequest request, CancellationToken ct = default)
        {
            try
            {
                var result = await _service.CreateAsync(request, ct);
                return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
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
        public async Task<ActionResult<InstitutionDto>> Update(int id, InstitutionRequest request, CancellationToken ct = default)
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
