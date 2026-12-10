namespace ClassMate.Models
{
    public record DashboardDeadline(string Title, DateTimeOffset DueAtUtc, int? CourseId);

    public record DashboardPage(
        string? DisplayName,
        IReadOnlyList<CourseDto>? Courses,
        IReadOnlyList<DashboardDeadline>? Deadlines,
        int? ConversationCount,
        bool HasStudentAccess,
        bool CanManageUsers);
}
