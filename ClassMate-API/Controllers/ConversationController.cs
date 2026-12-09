using System.Security.Authentication;
using ClassMate_API.DTOs;
using ClassMate_API.Identity;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassMate_API.Controllers
{
    [ApiController]
    [Route("api/conversations")]
    [Authorize(Policy = ApplicationRoles.Student)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class ConversationController : ControllerBase
    {
        private readonly IConversationService _service;
        private readonly IRequestUser _currentUser;

        public ConversationController(IConversationService service, IRequestUser currentUser)
        {
            _service = service;
            _currentUser = currentUser;
        }

        // GET: api/conversations
        // The chats of the signed in student
        [HttpGet]
        public async Task<ActionResult<List<ConversationDto>>> GetMyConversations()
        {
            try
            {
                var conversations = await _service.GetMyConversationsAsync(_currentUser.Id);
                return Ok(conversations);
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
        }

        // GET: api/conversations/5
        // One chat with its messages
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ConversationDto>> GetConversation(int id)
        {
            try
            {
                var conversation = await _service.GetConversationAsync(id, _currentUser.Id);
                if (conversation == null)
                {
                    return NotFound();
                }
                return Ok(conversation);
            }
            catch (AuthenticationException)
            {
                return Unauthorized();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpPost("{id:int}/messages")]
        public async Task<ActionResult<MessageDto>> SendMessage(int id, SendMessageDto dto)
        {
            try
            {
                var message = await _service.SendMessageAsync(id, _currentUser.Id, dto.Body);
                if (message == null)
                {
                    return NotFound();
                }
                return CreatedAtAction(nameof(GetConversation), new { id }, message);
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
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }
    }
}
