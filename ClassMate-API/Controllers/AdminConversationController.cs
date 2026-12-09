using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Route("api/admin/conversations")]
    [Authorize(Policy = ApplicationRoles.Admin)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AdminConversationController : ControllerBase
    {
        private readonly IConversationService _service;

        public AdminConversationController(IConversationService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<List<ConversationDto>>> GetAll()
        {
            var conversations = await _service.GetAllConversationsAsync();
            return Ok(conversations);
        }

        [HttpPost("{id:int}/archive")]
        public async Task<IActionResult> Archive(int id)
        {
            bool archived = await _service.ArchiveConversationAsync(id);
            if (!archived)
            {
                return NotFound();
            }
            return NoContent();
        }
    }
}
