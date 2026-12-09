namespace ClassMate.Models
{
    // JSON response models mirror the API contracts; forms can add Joseph's ViewModels later.
    public class InstitutionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int MaxCourseEnrollment { get; set; }
    }

    public class SemesterDto
    {
        public int Id { get; set; }
        public int InstitutionId { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
    }

    public class CourseDto
    {
        public int Id { get; set; }
        public int InstitutionId { get; set; }
        public int SemesterId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
    }
}
