using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClassMate.Models
{
    public record CourseConversation(int Id, string Title, string? CourseCode, List<CourseMessage> Messages);
    public record CourseMessage(string SenderName, string Body, DateTime SentAtUtc);

    public record CoursesPage(InstitutionDto Institution, int? SemesterId, IReadOnlyList<SelectListItem> Semesters,
        IReadOnlyList<CourseDto> Available, IReadOnlyList<CourseDto> Enrolled, IReadOnlyList<CourseConversation>? Chats,
        CourseConversation? History, bool HistoryUnavailable);
}
