using ClassMate_API.Data;
using ClassMate_API.DTOs;
using ClassMate_API.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClassMate_API.Services
{
    public class ConversationService : IConversationService
    {
        private readonly AppDbContext _context;

        public ConversationService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<ConversationDto>> GetMyConversationsAsync(string userId)
        {
            // Every course the student takes has a course chat. Create the ones that don't exist yet.
            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                .Where(e => e.UserId == userId)
                .ToListAsync();

            foreach (var enrollment in enrollments)
            {
                bool exists = await _context.Conversations
                    .AnyAsync(c => c.IsDefaultCourseChat && c.CourseId == enrollment.CourseId);
                if (!exists)
                {
                    var chat = new Conversation
                    {
                        InstitutionId = enrollment.InstitutionId,
                        CourseId = enrollment.CourseId,
                        IsDefaultCourseChat = true,
                        Title = enrollment.Course.Title,
                        CreatedAtUtc = DateTime.UtcNow
                    };
                    _context.Conversations.Add(chat);
                    try
                    {
                        await _context.SaveChangesAsync();
                    }
                    catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqlite && sqlite.SqliteExtendedErrorCode == 2067)
                    {
                        _context.Entry(chat).State = EntityState.Detached;
                    }
                }
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // The chats of the courses the student takes
            return await _context.Conversations
                .Where(c => c.IsDefaultCourseChat
                         && _context.Enrollments.Any(e => e.UserId == userId && e.CourseId == c.CourseId))
                .OrderBy(c => c.Title)
                .Select(c => new ConversationDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    CourseCode = c.Course != null ? c.Course.Code : null,
                    IsArchived = c.IsArchived || (c.Course != null && c.Course.Semester.EndDate < today)
                })
                .ToListAsync();
        }

        public async Task<ConversationDto?> GetConversationAsync(int id, string userId)
        {
            var conversation = await _context.Conversations.FindAsync(id);
            if (conversation == null)
            {
                return null;
            }

            await EnsureMemberAsync(conversation, userId);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return await _context.Conversations
                .Where(c => c.Id == id)
                .Select(c => new ConversationDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    CourseCode = c.Course != null ? c.Course.Code : null,
                    IsArchived = c.IsArchived || (c.Course != null && c.Course.Semester.EndDate < today),
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageDto
                        {
                            Id = m.Id,
                            SenderName = m.Sender.User.DisplayName ?? m.Sender.User.UserName ?? string.Empty,
                            Body = m.Body,
                            SentAtUtc = m.CreatedAtUtc
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<MessageDto?> SendMessageAsync(int conversationId, string userId, string body)
        {
            var conversation = await _context.Conversations.FindAsync(conversationId);
            if (conversation == null)
            {
                return null;
            }

            await EnsureMemberAsync(conversation, userId);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            bool semesterEnded = await _context.Courses
                .AnyAsync(c => c.Id == conversation.CourseId && c.Semester.EndDate < today);
            if (conversation.IsArchived || semesterEnded)
            {
                throw new InvalidOperationException("This chat is archived and read-only.");
            }

            string text = body.Trim();
            if (text.Length == 0)
            {
                throw new ArgumentException("A message cannot be empty.");
            }

            bool isParticipant = await _context.ConversationParticipants
                .AnyAsync(p => p.ConversationId == conversationId && p.UserId == userId);
            if (!isParticipant)
            {
                var participant = new ConversationParticipant
                {
                    ConversationId = conversationId,
                    UserId = userId,
                    InstitutionId = conversation.InstitutionId,
                    JoinedAtUtc = DateTime.UtcNow
                };
                _context.ConversationParticipants.Add(participant);
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqlite && sqlite.SqliteExtendedErrorCode == 1555)
                {
                    _context.Entry(participant).State = EntityState.Detached;
                }
            }

            var message = new Message
            {
                ConversationId = conversationId,
                SenderId = userId,
                Body = text,
                CreatedAtUtc = DateTime.UtcNow
            };
            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            return await _context.Messages
                .Where(m => m.Id == message.Id)
                .Select(m => new MessageDto
                {
                    Id = m.Id,
                    SenderName = m.Sender.User.DisplayName ?? m.Sender.User.UserName ?? string.Empty,
                    Body = m.Body,
                    SentAtUtc = m.CreatedAtUtc
                })
                .FirstAsync();
        }

        public async Task<List<ConversationDto>> GetAllConversationsAsync()
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return await _context.Conversations
                .OrderBy(c => c.Title)
                .Select(c => new ConversationDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    CourseCode = c.Course != null ? c.Course.Code : null,
                    IsArchived = c.IsArchived || (c.Course != null && c.Course.Semester.EndDate < today)
                })
                .ToListAsync();
        }

        public async Task<bool> ArchiveConversationAsync(int id)
        {
            var conversation = await _context.Conversations.FindAsync(id);
            if (conversation == null)
            {
                return false;
            }

            conversation.IsArchived = true;
            await _context.SaveChangesAsync();
            return true;
        }

        // A course chat is only for the students who take that course
        private async Task EnsureMemberAsync(Conversation conversation, string userId)
        {
            bool takesTheCourse = await _context.Enrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == conversation.CourseId);

            if (!takesTheCourse)
            {
                throw new UnauthorizedAccessException("You are not a member of this chat.");
            }
        }
    }
}
