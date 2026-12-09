using System.ComponentModel.DataAnnotations;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Route("api/email-domains")]
    [Authorize(Roles = ApplicationRoles.Admin)]
    public class EmailDomainController : ControllerBase
    {
        private readonly IEmailDomainService _service;

        public EmailDomainController(IEmailDomainService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<EmailDomainDto>>> List(CancellationToken ct = default)
        {
            var results = await _service.ListAsync(ct);
            return Ok(results);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EmailDomainDto>> Get(int id, CancellationToken ct = default)
        {
            var result = await _service.GetAsync(id, ct);
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<EmailDomainDto>> Create(EmailDomainRequest request, CancellationToken ct = default)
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
        public async Task<ActionResult<EmailDomainDto>> Update(int id, EmailDomainRequest request, CancellationToken ct = default)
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
