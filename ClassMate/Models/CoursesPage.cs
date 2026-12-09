using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClassMate.Models
{
    public class CourseConversation
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? CourseCode { get; set; }
        public bool IsArchived { get; set; }
        public List<CourseMessage> Messages { get; set; } = new List<CourseMessage>();
    }

    public class CourseMessage
    {
        public string SenderName { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime SentAtUtc { get; set; }
    }

    public class CoursesPage
    {
        public InstitutionDto Institution { get; set; } = new InstitutionDto();
        public int? SemesterId { get; set; }
        public IReadOnlyList<SelectListItem> Semesters { get; set; } = new List<SelectListItem>();
        public IReadOnlyList<CourseDto> Available { get; set; } = new List<CourseDto>();
        public IReadOnlyList<CourseDto> Enrolled { get; set; } = new List<CourseDto>();
        public IReadOnlyList<CourseConversation>? Chats { get; set; }
        public CourseConversation? History { get; set; }
        public bool HistoryUnavailable { get; set; }
    }
}
