namespace ClassMate.Models
{
    public class DashboardDeadline
    {
        public string Title { get; set; } = string.Empty;
        public DateTimeOffset DueAtUtc { get; set; }
        public int? CourseId { get; set; }
    }

    public class DashboardPage
    {
        public string? DisplayName { get; set; }
        public IReadOnlyList<CourseDto>? Courses { get; set; }
        public IReadOnlyList<DashboardDeadline>? Deadlines { get; set; }
        public int? ConversationCount { get; set; }
        public bool HasStudentAccess { get; set; }
        public bool CanManageUsers { get; set; }

        public DashboardPage(string? displayName, IReadOnlyList<CourseDto>? courses,
            IReadOnlyList<DashboardDeadline>? deadlines, int? conversationCount,
            bool hasStudentAccess, bool canManageUsers)
        {
            DisplayName = displayName;
            Courses = courses;
            Deadlines = deadlines;
            ConversationCount = conversationCount;
            HasStudentAccess = hasStudentAccess;
            CanManageUsers = canManageUsers;
        }
    }
}
