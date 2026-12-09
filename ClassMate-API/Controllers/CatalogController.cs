using System.Security.Authentication;
using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Route("api/catalog")]
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class CatalogController : ControllerBase
    {
        private readonly ICatalogService _service;

        public CatalogController(ICatalogService service)
        {
            _service = service;
        }

        [HttpGet("institution")]
        public async Task<ActionResult<InstitutionDto>> GetInstitution(CancellationToken ct = default)
        {
            try
            {
                return Ok(await _service.GetInstitutionAsync(ct));
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
        }

        [HttpGet("semesters")]
        public async Task<ActionResult<List<SemesterDto>>> GetSemesters(CancellationToken ct = default)
        {
            try
            {
                return Ok(await _service.GetSemestersAsync(ct));
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
        }

        [HttpGet("courses")]
        public async Task<ActionResult<List<CourseDto>>> GetCourses([FromQuery] int semesterId, CancellationToken ct = default)
        {
            try
            {
                return Ok(await _service.GetCoursesAsync(semesterId, ct));
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
